using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Automation.Domain;

namespace Automation.Application
{
    public sealed class AiStructuredAnswer
    {
        public string QuestionId { get; set; }
        public List<string> SelectedAnswers { get; set; }
        public string Explanation { get; set; }
        public double Confidence { get; set; }

        public AiStructuredAnswer()
        {
            SelectedAnswers = new List<string>();
        }
    }

    /// <summary>
    /// M10 (FR-29, FR-30, TD-05): Điều phối vòng lặp Quan sát -> AI Đa phương thức / Kho kiến thức -> Chuẩn bị lệnh điền & nộp.
    /// Không phụ thuộc trực tiếp vào tầng HTTP hay WPF để dễ kiểm thử đơn vị và tái sử dụng.
    /// </summary>
    public sealed class StudyAssistantOrchestrator
    {
        public const string DefaultSystemPrompt =
            "Ban la tro ly giai bai tap chinh xac cua SATW. " +
            "Hay phan tich noi dung van ban va/hoac hinh anh duoc cung cap, sau do tra ve DUY NHAT mot doi tuong JSON hop le (khong them chu ngoai JSON) theo cau truc: " +
            "{\"answers\":[{\"questionId\":\"q1\",\"selectedAnswers\":[\"noi dung dap an chinh xac\"],\"explanation\":\"giai thich ngan gon bang tieng Viet\",\"confidence\":0.95}]}. " +
            "Voi cau trac nghiem, selectedAnswers phai ghi dung NOI DUNG dap an (khong chi ghi chu cai A/B/C/D).";

        private readonly AnswerResolver answerResolver;

        public StudyAssistantOrchestrator(KnowledgeStore knowledgeStore)
        {
            if (knowledgeStore == null) throw new ArgumentNullException("knowledgeStore");
            this.answerResolver = new AnswerResolver(knowledgeStore);
        }

        public static string BuildUserPrompt(StudyCapturePayload payload)
        {
            if (payload == null) throw new ArgumentNullException("payload");
            var sb = new StringBuilder();
            if (!String.IsNullOrWhiteSpace(payload.PageTitle))
                sb.AppendLine("Tieu de trang/ung dung: " + payload.PageTitle.Trim());

            if (payload.Questions != null && payload.Questions.Count > 0)
            {
                sb.AppendLine("Danh sach cau hoi can giai:");
                for (int i = 0; i < payload.Questions.Count; i++)
                {
                    StudyQuestionItem q = payload.Questions[i];
                    string qid = String.IsNullOrWhiteSpace(q.QuestionId) ? ("q" + (i + 1)) : q.QuestionId.Trim();
                    sb.AppendLine("- [" + qid + "] (" + q.Kind + "): " + (q.QuestionText ?? "").Trim());
                    if (q.Options != null && q.Options.Count > 0)
                    {
                        for (int j = 0; j < q.Options.Count; j++)
                        {
                            StudyOption opt = q.Options[j];
                            string lbl = String.IsNullOrWhiteSpace(opt.Label) ? ((j + 1).ToString()) : opt.Label.Trim();
                            sb.AppendLine("    * " + lbl + ": " + (opt.Text ?? "").Trim());
                        }
                    }
                }
            }
            else if (!String.IsNullOrWhiteSpace(payload.RawText))
            {
                sb.AppendLine("Noi dung bai tap (dat questionId la \"q1\" neu co 1 cau, hoac \"q1\", \"q2\"... neu co nhieu cau):");
                sb.AppendLine(payload.RawText.Trim());
            }
            else if (payload.ImagePngBytes != null && payload.ImagePngBytes.Length > 0)
            {
                sb.AppendLine("Hay doc bai tap trong hinh anh dinh kem va tra ve JSON dap an (questionId \"q1\", \"q2\"...).");
            }

            return sb.ToString().Trim();
        }

        public async Task<StudySolveResult> SolveAsync(
            StudyCapturePayload payload,
            AiStrategy strategy,
            SubmitMode mode,
            IEnumerable<string> allowedPlatforms,
            Func<string, string, byte[], CancellationToken, Task<string>> aiInvoker,
            CancellationToken ct)
        {
            if (payload == null) throw new ArgumentNullException("payload");

            var result = new StudySolveResult
            {
                PlatformId = payload.PlatformId ?? "",
                PageUrl = payload.PageUrl ?? "",
                RequestedMode = mode
            };

            List<StudyQuestionItem> questions = NormalizeQuestions(payload);
            Dictionary<string, AiStructuredAnswer> aiByQuestion = new Dictionary<string, AiStructuredAnswer>(StringComparer.OrdinalIgnoreCase);

            if (strategy != AiStrategy.KnowledgeOnly && aiInvoker != null)
            {
                string userPrompt = BuildUserPrompt(payload);
                if (!String.IsNullOrWhiteSpace(userPrompt) || (payload.ImagePngBytes != null && payload.ImagePngBytes.Length > 0))
                {
                    result.AiCalled = true;
                    string rawResponse = await aiInvoker(DefaultSystemPrompt, userPrompt, payload.ImagePngBytes, ct).ConfigureAwait(false);
                    result.RawAiResponse = rawResponse ?? "";
                    List<AiStructuredAnswer> parsed = ParseAiAnswers(rawResponse);
                    for (int i = 0; i < parsed.Count; i++)
                    {
                        AiStructuredAnswer a = parsed[i];
                        string key = !String.IsNullOrWhiteSpace(a.QuestionId) ? a.QuestionId.Trim() : ("q" + (i + 1));
                        if (!aiByQuestion.ContainsKey(key))
                            aiByQuestion[key] = a;
                    }

                    // Nếu đầu vào là văn bản/ảnh tự do (chưa tách sẵn câu) mà AI trả về nhiều câu, mở rộng danh sách câu hỏi.
                    if (payload.Questions.Count == 0 && parsed.Count > 1)
                    {
                        questions.Clear();
                        for (int i = 0; i < parsed.Count; i++)
                        {
                            string qid = !String.IsNullOrWhiteSpace(parsed[i].QuestionId) ? parsed[i].QuestionId.Trim() : ("q" + (i + 1));
                            questions.Add(new StudyQuestionItem
                            {
                                QuestionId = qid,
                                QuestionText = "Câu " + (i + 1),
                                Kind = StudyQuestionKind.ShortText
                            });
                        }
                    }
                }
            }

            var guard = new SubmissionGuard(allowedPlatforms);
            bool allResolved = questions.Count > 0;
            bool allAutoAllowed = questions.Count > 0;
            string firstHoldReason = "";

            for (int i = 0; i < questions.Count; i++)
            {
                StudyQuestionItem q = questions[i];
                string qid = !String.IsNullOrWhiteSpace(q.QuestionId) ? q.QuestionId.Trim() : ("q" + (i + 1));
                string lookupKey = !String.IsNullOrWhiteSpace(q.QuestionText) ? q.QuestionText.Trim() : qid;

                AiStructuredAnswer aiAns;
                aiByQuestion.TryGetValue(qid, out aiAns);
                if (aiAns == null && questions.Count == 1 && aiByQuestion.Count == 1)
                {
                    foreach (var kv in aiByQuestion) { aiAns = kv.Value; break; }
                }

                string aiJoined = (aiAns != null && aiAns.SelectedAnswers != null && aiAns.SelectedAnswers.Count > 0)
                    ? String.Join("; ", aiAns.SelectedAnswers.ToArray())
                    : null;

                AnswerResolution resolution = answerResolver.Resolve(
                    lookupKey,
                    strategy,
                    delegate { return aiJoined; });

                var solved = new StudySolvedItem
                {
                    QuestionId = qid,
                    QuestionText = q.QuestionText ?? qid,
                    ResolutionState = resolution.State,
                    Explanation = aiAns != null ? (aiAns.Explanation ?? "") : "",
                    Confidence = aiAns != null ? aiAns.Confidence : (resolution.State == AnswerResolutionState.Resolved ? 1.0 : 0.0),
                    Source = DetermineSource(strategy, resolution),
                    StatusNote = TranslateResolutionNote(strategy, resolution)
                };

                if (resolution.State == AnswerResolutionState.Resolved)
                {
                    if (aiAns != null && aiAns.SelectedAnswers != null && aiAns.SelectedAnswers.Count > 1 &&
                        strategy == AiStrategy.AiFirst)
                    {
                        solved.SelectedAnswers.AddRange(aiAns.SelectedAnswers);
                    }
                    else if (!String.IsNullOrWhiteSpace(resolution.SelectedAnswerText))
                    {
                        solved.SelectedAnswers.Add(resolution.SelectedAnswerText);
                    }
                }
                else
                {
                    allResolved = false;
                    if (String.IsNullOrEmpty(firstHoldReason))
                        firstHoldReason = solved.StatusNote;
                }

                if (!guard.CanAutoSubmit(result.PlatformId, mode, resolution))
                    allAutoAllowed = false;

                result.Items.Add(solved);
            }

            result.CanAutoSubmit = mode == SubmitMode.Auto && allResolved && allAutoAllowed;
            if (mode == SubmitMode.Suggest)
                result.GuardMessage = "Chế độ Suggest: chỉ hiển thị gợi ý, không tự điền hay nộp bài.";
            else if (mode == SubmitMode.Manual)
                result.GuardMessage = allResolved
                    ? "Chế độ Manual: sẵn sàng tự điền đáp án và dừng lại để bạn kiểm tra, tự nộp bài."
                    : "Chế độ Manual: có câu chưa rõ đáp án (" + firstHoldReason + "), vui lòng kiểm tra trước khi điền.";
            else
            {
                if (result.CanAutoSubmit)
                    result.GuardMessage = "Chế độ Auto hợp lệ: đủ đáp án, không xung đột và thuộc nền tảng được phép.";
                else if (!allResolved)
                    result.GuardMessage = "Chặn tự nộp (Auto): " + firstHoldReason;
                else
                    result.GuardMessage = "Chặn tự nộp (Auto): nền tảng '" + (String.IsNullOrWhiteSpace(result.PlatformId) ? "(trống)" : result.PlatformId) + "' chưa nằm trong danh sách được phép nộp tự động.";
            }

            return result;
        }

        public static StudyFillCommand CreateFillCommand(StudySolveResult solveResult)
        {
            if (solveResult == null) throw new ArgumentNullException("solveResult");
            var cmd = new StudyFillCommand
            {
                CommandId = Guid.NewGuid().ToString("N"),
                PlatformId = solveResult.PlatformId ?? "",
                PageUrl = solveResult.PageUrl ?? "",
                Mode = solveResult.RequestedMode,
                AllowSubmit = solveResult.RequestedMode == SubmitMode.Auto && solveResult.CanAutoSubmit
            };
            if (solveResult.Items != null)
            {
                for (int i = 0; i < solveResult.Items.Count; i++)
                {
                    if (solveResult.Items[i].ResolutionState == AnswerResolutionState.Resolved &&
                        solveResult.Items[i].SelectedAnswers.Count > 0)
                    {
                        cmd.Items.Add(solveResult.Items[i]);
                    }
                }
            }
            return cmd;
        }

        public static List<AiStructuredAnswer> ParseAiAnswers(string rawText)
        {
            var list = new List<AiStructuredAnswer>();
            if (String.IsNullOrWhiteSpace(rawText)) return list;

            string json = ExtractJsonBlock(rawText);
            if (!String.IsNullOrEmpty(json))
            {
                List<AiStructuredAnswer> parsed = TryParseAnswersJson(json);
                if (parsed.Count > 0) return parsed;
            }

            // Fallback: nếu AI trả văn bản thuần không theo JSON, gói thành 1 đáp án q1 để người dùng xem/sửa.
            var fallback = new AiStructuredAnswer
            {
                QuestionId = "q1",
                Explanation = "Phản hồi dạng văn bản tự do từ AI.",
                Confidence = 0.6
            };
            fallback.SelectedAnswers.Add(rawText.Trim());
            list.Add(fallback);
            return list;
        }

        private static List<StudyQuestionItem> NormalizeQuestions(StudyCapturePayload payload)
        {
            var list = new List<StudyQuestionItem>();
            if (payload.Questions != null && payload.Questions.Count > 0)
            {
                list.AddRange(payload.Questions);
            }
            else
            {
                string summary = !String.IsNullOrWhiteSpace(payload.RawText)
                    ? payload.RawText.Trim()
                    : (payload.ImagePngBytes != null && payload.ImagePngBytes.Length > 0 ? "[Bài tập từ ảnh chụp màn hình]" : "");
                if (!String.IsNullOrEmpty(summary))
                {
                    list.Add(new StudyQuestionItem
                    {
                        QuestionId = "q1",
                        QuestionText = summary.Length > 240 ? summary.Substring(0, 240) : summary,
                        Kind = StudyQuestionKind.ShortText
                    });
                }
            }
            return list;
        }

        private static string DetermineSource(AiStrategy strategy, AnswerResolution resolution)
        {
            if (strategy == AiStrategy.KnowledgeOnly) return "Kho kiến thức";
            if (strategy == AiStrategy.AiVerify && resolution.State == AnswerResolutionState.Resolved) return "AI + Kho xác minh";
            if (resolution.Reason != null && resolution.Reason.IndexOf("fallback", StringComparison.OrdinalIgnoreCase) >= 0) return "Kho kiến thức (dự phòng)";
            return resolution.AiCalled ? "AI" : "Kho kiến thức";
        }

        private static string TranslateResolutionNote(AiStrategy strategy, AnswerResolution resolution)
        {
            if (resolution.State == AnswerResolutionState.Resolved) return "Đã có đáp án";
            if (resolution.State == AnswerResolutionState.ConflictHold)
                return "Xung đột đáp án giữa AI và Kho kiến thức — chờ người dùng chọn.";
            if (strategy == AiStrategy.KnowledgeOnly)
                return "Không tìm thấy đáp án trong kho.";
            return "AI không thể trả lời được. Vui lòng kiểm tra và tiếp quản.";
        }

        private static string ExtractJsonBlock(string text)
        {
            int start = text.IndexOf('{');
            int end = text.LastIndexOf('}');
            if (start >= 0 && end > start)
                return text.Substring(start, end - start + 1);
            return null;
        }

        // Bộ đọc JSON nhẹ thuần C# 5 trong Automation.Core (không cần phụ thuộc System.Web.Extensions).
        private static List<AiStructuredAnswer> TryParseAnswersJson(string json)
        {
            var results = new List<AiStructuredAnswer>();
            try
            {
                int pos = 0;
                object root = ReadJsonValue(json, ref pos);
                var dict = root as Dictionary<string, object>;
                if (dict == null) return results;

                object answersObj;
                if (!dict.TryGetValue("answers", out answersObj)) return results;
                var arr = answersObj as List<object>;
                if (arr == null) return results;

                for (int i = 0; i < arr.Count; i++)
                {
                    var item = arr[i] as Dictionary<string, object>;
                    if (item == null) continue;
                    var ans = new AiStructuredAnswer();
                    ans.QuestionId = GetString(item, "questionId");
                    ans.Explanation = GetString(item, "explanation");
                    ans.Confidence = GetDouble(item, "confidence", 0.8);

                    object selObj;
                    if (item.TryGetValue("selectedAnswers", out selObj))
                    {
                        var selList = selObj as List<object>;
                        if (selList != null)
                        {
                            for (int j = 0; j < selList.Count; j++)
                            {
                                string s = selList[j] != null ? selList[j].ToString().Trim() : "";
                                if (!String.IsNullOrEmpty(s)) ans.SelectedAnswers.Add(s);
                            }
                        }
                        else if (selObj != null && !String.IsNullOrWhiteSpace(selObj.ToString()))
                        {
                            ans.SelectedAnswers.Add(selObj.ToString().Trim());
                        }
                    }
                    else
                    {
                        string single = GetString(item, "answer");
                        if (!String.IsNullOrWhiteSpace(single)) ans.SelectedAnswers.Add(single.Trim());
                    }

                    if (ans.SelectedAnswers.Count > 0 || !String.IsNullOrWhiteSpace(ans.QuestionId))
                        results.Add(ans);
                }
            }
            catch
            {
                return new List<AiStructuredAnswer>();
            }
            return results;
        }

        private static string GetString(Dictionary<string, object> dict, string key)
        {
            object val;
            return dict.TryGetValue(key, out val) && val != null ? val.ToString() : "";
        }

        private static double GetDouble(Dictionary<string, object> dict, string key, double fallback)
        {
            object val;
            if (!dict.TryGetValue(key, out val) || val == null) return fallback;
            double d;
            return Double.TryParse(val.ToString(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out d) ? d : fallback;
        }

        private static object ReadJsonValue(string s, ref int i)
        {
            SkipWs(s, ref i);
            if (i >= s.Length) return null;
            char c = s[i];
            if (c == '{') return ReadJsonObject(s, ref i);
            if (c == '[') return ReadJsonArray(s, ref i);
            if (c == '"') return ReadJsonString(s, ref i);
            if (c == 't' && i + 4 <= s.Length && s.Substring(i, 4) == "true") { i += 4; return true; }
            if (c == 'f' && i + 5 <= s.Length && s.Substring(i, 5) == "false") { i += 5; return false; }
            if (c == 'n' && i + 4 <= s.Length && s.Substring(i, 4) == "null") { i += 4; return null; }
            return ReadJsonNumber(s, ref i);
        }

        private static Dictionary<string, object> ReadJsonObject(string s, ref int i)
        {
            var dict = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            i++; // '{'
            while (i < s.Length)
            {
                SkipWs(s, ref i);
                if (i < s.Length && s[i] == '}') { i++; break; }
                string key = ReadJsonString(s, ref i);
                SkipWs(s, ref i);
                if (i < s.Length && s[i] == ':') i++;
                object val = ReadJsonValue(s, ref i);
                if (key != null) dict[key] = val;
                SkipWs(s, ref i);
                if (i < s.Length && s[i] == ',') i++;
            }
            return dict;
        }

        private static List<object> ReadJsonArray(string s, ref int i)
        {
            var list = new List<object>();
            i++; // '['
            while (i < s.Length)
            {
                SkipWs(s, ref i);
                if (i < s.Length && s[i] == ']') { i++; break; }
                list.Add(ReadJsonValue(s, ref i));
                SkipWs(s, ref i);
                if (i < s.Length && s[i] == ',') i++;
            }
            return list;
        }

        private static string ReadJsonString(string s, ref int i)
        {
            if (i >= s.Length || s[i] != '"') return null;
            i++;
            var sb = new StringBuilder();
            while (i < s.Length)
            {
                char c = s[i++];
                if (c == '"') return sb.ToString();
                if (c == '\\' && i < s.Length)
                {
                    char e = s[i++];
                    switch (e)
                    {
                        case '"': sb.Append('"'); break;
                        case '\\': sb.Append('\\'); break;
                        case '/': sb.Append('/'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case 'u':
                            if (i + 4 <= s.Length)
                            {
                                int code;
                                if (Int32.TryParse(s.Substring(i, 4), System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture, out code))
                                    sb.Append((char)code);
                                i += 4;
                            }
                            break;
                        default: sb.Append(e); break;
                    }
                }
                else
                {
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }

        private static string ReadJsonNumber(string s, ref int i)
        {
            int start = i;
            while (i < s.Length && "0123456789+-eE.".IndexOf(s[i]) >= 0) i++;
            return s.Substring(start, i - start);
        }

        private static void SkipWs(string s, ref int i)
        {
            while (i < s.Length && Char.IsWhiteSpace(s[i])) i++;
        }
    }
}
