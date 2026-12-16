using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Automation.Application;
using Automation.Bootstrap;
using Automation.Domain;
using Automation.Infrastructure;

static class StudyAssistantMvpChecks
{
    public static void Run(Action<bool, string> check)
    {
        RunAsync(check).GetAwaiter().GetResult();
    }

    private static async Task RunAsync(Action<bool, string> check)
    {
        // 1. JSON parser chịu được markdown fence và tiếng Việt
        string fenced = "```json\n{\"answers\":[{\"questionId\":\"q1\",\"selectedAnswers\":[\"Hà Nội\"],\"explanation\":\"Thủ đô Việt Nam\",\"confidence\":0.98}]}\n```";
        List<AiStructuredAnswer> parsed = StudyAssistantOrchestrator.ParseAiAnswers(fenced);
        check(parsed.Count == 1 && parsed[0].QuestionId == "q1" && parsed[0].SelectedAnswers.Count == 1 && parsed[0].SelectedAnswers[0] == "Hà Nội",
            "M10-JSON-01 parse fenced Vietnamese JSON");

        // 2. Orchestrator: AiFirst + Auto trên nền tảng được phép -> CanAutoSubmit = true
        var kb = new KnowledgeStore();
        var orch = new StudyAssistantOrchestrator(kb);
        var payload = new StudyCapturePayload
        {
            SourceKind = "BrowserDom",
            PlatformId = "docs.google.com",
            PageUrl = "https://docs.google.com/forms/d/sample",
            Questions = new List<StudyQuestionItem>
            {
                new StudyQuestionItem
                {
                    QuestionId = "q1",
                    QuestionText = "Thủ đô của Việt Nam là gì?",
                    Kind = StudyQuestionKind.SingleChoice,
                    Options = new List<StudyOption>
                    {
                        new StudyOption { Label = "A", Text = "Hà Nội" },
                        new StudyOption { Label = "B", Text = "Đà Nẵng" }
                    }
                }
            }
        };

        StudySolveResult autoRes = await orch.SolveAsync(
            payload,
            AiStrategy.AiFirst,
            SubmitMode.Auto,
            new string[] { "docs.google.com" },
            delegate(string sys, string usr, byte[] img, CancellationToken ct) { return Task.FromResult(fenced); },
            CancellationToken.None);
        StudyFillCommand autoCmd = StudyAssistantOrchestrator.CreateFillCommand(autoRes);
        check(autoRes.CanAutoSubmit && autoCmd.AllowSubmit && autoCmd.Items.Count == 1 && autoCmd.Items[0].PrimaryAnswerText == "Hà Nội",
            "M10-SOLVE-01 Auto mode approves allowed platform with resolved answers");

        // 3. Orchestrator: Manual mode không bao giờ AllowSubmit
        StudySolveResult manualRes = await orch.SolveAsync(
            payload,
            AiStrategy.AiFirst,
            SubmitMode.Manual,
            new string[] { "docs.google.com" },
            delegate(string sys, string usr, byte[] img, CancellationToken ct) { return Task.FromResult(fenced); },
            CancellationToken.None);
        StudyFillCommand manualCmd = StudyAssistantOrchestrator.CreateFillCommand(manualRes);
        check(!manualRes.CanAutoSubmit && !manualCmd.AllowSubmit && manualCmd.Items.Count == 1,
            "M10-SOLVE-02 Manual mode fills without auto-submit");

        // 4. Orchestrator: AiVerify phát hiện xung đột với Kho kiến thức -> chặn Auto
        kb.AddOrUpdate(new KnowledgeEntry
        {
            QuestionKey = "Thủ đô của Việt Nam là gì?",
            SourceRef = "sgk-dia-ly",
            Revision = 1,
            Answer = "Thành phố Hồ Chí Minh",
            Verified = true
        });
        StudySolveResult conflictRes = await orch.SolveAsync(
            payload,
            AiStrategy.AiVerify,
            SubmitMode.Auto,
            new string[] { "docs.google.com" },
            delegate(string sys, string usr, byte[] img, CancellationToken ct) { return Task.FromResult(fenced); },
            CancellationToken.None);
        check(!conflictRes.CanAutoSubmit && conflictRes.Items.Count == 1 && conflictRes.Items[0].ResolutionState == AnswerResolutionState.ConflictHold,
            "M10-SOLVE-03 AiVerify holds conflict and blocks Auto submit");

        // 5. OnlineAiHttpClient: chặn gửi ảnh khi không có quyền DataClass.Screenshot (FR-27)
        var policy = new OnlinePolicy();
        await policy.SetModeAsync(OnlineMode.Online, CancellationToken.None);
        var router = new ProviderRouter(policy, 0m);
        var httpClient = new OnlineAiHttpClient(policy, router);
        var textOnlyScope = new MachineScope { Allowed = true, AllowProposal = true, AllowedData = new DataClass[] { DataClass.Text } };
        var cfg = new AiProviderConfig
        {
            ProviderId = "gemini-api",
            EndpointUrl = "https://generativelanguage.googleapis.com/v1beta",
            Model = "gemini-2.5-flash",
            ApiKey = "test-secret-key-12345",
            ApiFormat = AiApiFormat.Gemini,
            IsFreeTier = true
        };
        bool blockedImage = false;
        try
        {
            await httpClient.SendMultimodalAsync(cfg, textOnlyScope, "sys", "usr", new byte[] { 137, 80, 78, 71 }, CancellationToken.None);
        }
        catch (InvalidOperationException ex)
        {
            blockedImage = ex.Message.IndexOf("ảnh", StringComparison.OrdinalIgnoreCase) >= 0;
        }
        check(blockedImage, "M10-MULTIMODAL-01 blocks screenshot when DataClass.Screenshot not granted");

        // 6. Gemini & OpenAI-compatible payload + response extraction
        string gemReq = OnlineAiHttpClient.BuildGeminiRequestJson("sys", "cau hoi", "AAAA");
        string oaiReq = OnlineAiHttpClient.BuildOpenAiRequestJson("gpt-4o-mini", "sys", "cau hoi", "AAAA");
        string gemParsed = OnlineAiHttpClient.ExtractAssistantText(
            AiApiFormat.Gemini,
            "{\"candidates\":[{\"content\":{\"parts\":[{\"text\":\"{\\\"answers\\\":[]}\"}]}}]}");
        string oaiParsed = OnlineAiHttpClient.ExtractAssistantText(
            AiApiFormat.OpenAiCompatible,
            "{\"choices\":[{\"message\":{\"content\":\"{\\\"answers\\\":[]}\"}}]}");
        check(gemReq.Contains("inlineData") && oaiReq.Contains("image_url") && gemParsed == "{\"answers\":[]}" && oaiParsed == "{\"answers\":[]}",
            "M10-MULTIMODAL-02 Gemini and OpenAI-compatible JSON builders and extractors");

        // 7. LocalBridgeServer end-to-end HTTP loopback test (health, 401 auth, capture, command/next, report)
        int testPort = 17991;
        using (var bridge = new LocalBridgeServer(testPort, "tok-test-satw"))
        {
            StudyCapturePayload gotCapture = null;
            StudyFillReport gotReport = null;
            bridge.CaptureReceived += delegate(StudyCapturePayload p) { gotCapture = p; };
            bridge.FillReportReceived += delegate(StudyFillReport r) { gotReport = r; };
            bridge.Start();

            string health = HttpGet(bridge.BaseUrl + "health", null);
            check(health.Contains("\"ok\":true"), "M10-BRIDGE-01a health endpoint ok");

            int unauthorizedStatus = HttpGetStatus(bridge.BaseUrl + "command/next", "wrong-token");
            check(unauthorizedStatus == 401, "M10-BRIDGE-01b rejects invalid X-SATW-Token with 401");

            string capResp = HttpPostJson(
                bridge.BaseUrl + "capture",
                "tok-test-satw",
                "{\"pageTitle\":\"Quiz\",\"pageUrl\":\"https://docs.google.com/forms/1\",\"questions\":[{\"questionId\":\"q1\",\"questionText\":\"2+2=?\",\"kind\":\"SingleChoice\",\"options\":[{\"label\":\"A\",\"text\":\"4\"}]}]}");
            check(capResp.Contains("\"questionsReceived\":1") && gotCapture != null && gotCapture.PlatformId == "docs.google.com" && gotCapture.Questions.Count == 1,
                "M10-BRIDGE-01c receives DOM capture from extension");

            bridge.EnqueueFillCommand(manualCmd);
            string cmdResp = HttpGet(bridge.BaseUrl + "command/next", "tok-test-satw");
            check(cmdResp.Contains("\"hasCommand\":true") && cmdResp.Contains("\"allowSubmit\":false") && cmdResp.Contains("Hà Nội"),
                "M10-BRIDGE-01d dispatches queued fill command");

            string repResp = HttpPostJson(
                bridge.BaseUrl + "report",
                "tok-test-satw",
                "{\"commandId\":\"c1\",\"filledCount\":1,\"totalCount\":1,\"submitted\":false,\"details\":[\"q1 ok\"]}");
            check(repResp.Contains("\"ok\":true") && gotReport != null && gotReport.FilledCount == 1 && !gotReport.Submitted,
                "M10-BRIDGE-01e receives fill report");
        }

        // 8. WPF M10 tab controls exist (chạy trên luồng STA chuẩn của WPF)
        Exception wpfEx = null;
        var sta = new Thread((ThreadStart)delegate
        {
            try
            {
                var desktop = new Desktop();
                var view = desktop.View;
                foreach (string ctrl in new string[]
                {
                    "StudyApiFormatBox", "StudyEndpointInput", "StudyModelInput", "StudyApiKeyInput",
                    "StudyAllowScreenshotCheck", "StudyBridgeToggleButton", "StudyBridgeTokenBox",
                    "StudyPasteClipboardButton", "StudySnipScreenButton", "StudyInputTextBox",
                    "StudyStrategyBox", "StudySubmitModeBox", "StudyAllowedPlatformsInput",
                    "StudySolveButton", "StudySendFillButton", "StudyResultsList"
                })
                {
                    check(view.FindName(ctrl) != null, "M10-WPF-01 control " + ctrl);
                }
                view.Close();
            }
            catch (Exception ex) { wpfEx = ex; }
        });
        sta.SetApartmentState(ApartmentState.STA);
        sta.Start();
        sta.Join();
        if (wpfEx != null) throw wpfEx;
    }

    private static string HttpGet(string url, string token)
    {
        var req = (HttpWebRequest)WebRequest.Create(url);
        req.Method = "GET";
        if (!String.IsNullOrEmpty(token)) req.Headers["X-SATW-Token"] = token;
        using (var res = (HttpWebResponse)req.GetResponse())
        using (var sr = new StreamReader(res.GetResponseStream(), Encoding.UTF8))
            return sr.ReadToEnd();
    }

    private static int HttpGetStatus(string url, string token)
    {
        var req = (HttpWebRequest)WebRequest.Create(url);
        req.Method = "GET";
        if (!String.IsNullOrEmpty(token)) req.Headers["X-SATW-Token"] = token;
        try
        {
            using (var res = (HttpWebResponse)req.GetResponse())
                return (int)res.StatusCode;
        }
        catch (WebException ex)
        {
            var httpRes = ex.Response as HttpWebResponse;
            return httpRes != null ? (int)httpRes.StatusCode : 0;
        }
    }

    private static string HttpPostJson(string url, string token, string json)
    {
        var req = (HttpWebRequest)WebRequest.Create(url);
        req.Method = "POST";
        req.ContentType = "application/json; charset=utf-8";
        if (!String.IsNullOrEmpty(token)) req.Headers["X-SATW-Token"] = token;
        byte[] bytes = Encoding.UTF8.GetBytes(json);
        req.ContentLength = bytes.Length;
        using (var s = req.GetRequestStream()) s.Write(bytes, 0, bytes.Length);
        using (var res = (HttpWebResponse)req.GetResponse())
        using (var sr = new StreamReader(res.GetResponseStream(), Encoding.UTF8))
            return sr.ReadToEnd();
    }
}
