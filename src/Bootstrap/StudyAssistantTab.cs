using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Automation.Application;
using Automation.Domain;
using Automation.Infrastructure;

namespace Automation.Bootstrap
{
    public sealed partial class Desktop
    {
        LocalBridgeServer studyBridgeServer;
        StudyCapturePayload currentStudyCapture = new StudyCapturePayload();
        StudySolveResult currentStudySolveResult;
        bool studyBusy;

        void BindStudyAssistantTab()
        {
            var formatBox = Get<ComboBox>("StudyApiFormatBox");
            var endpointInput = Get<TextBox>("StudyEndpointInput");
            var modelInput = Get<TextBox>("StudyModelInput");
            var bridgeToggleBtn = Btn("StudyBridgeToggleButton");
            var bridgeTokenBox = Get<TextBox>("StudyBridgeTokenBox");
            var copyTokenBtn = Btn("StudyCopyTokenButton");
            var pasteClipBtn = Btn("StudyPasteClipboardButton");
            var snipBtn = Btn("StudySnipScreenButton");
            var clearBtn = Btn("StudyClearInputButton");
            var solveBtn = Btn("StudySolveButton");
            var sendFillBtn = Btn("StudySendFillButton");
            var copyAnsBtn = Btn("StudyCopyAnswerButton");

            if (formatBox == null || solveBtn == null) return;

            formatBox.SelectionChanged += delegate
            {
                if (endpointInput == null || modelInput == null) return;
                if (formatBox.SelectedIndex == 0)
                {
                    if (endpointInput.Text.IndexOf("openai.com", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        String.IsNullOrWhiteSpace(endpointInput.Text))
                        endpointInput.Text = "https://generativelanguage.googleapis.com/v1beta";
                    if (modelInput.Text == "gpt-4o-mini" || String.IsNullOrWhiteSpace(modelInput.Text))
                        modelInput.Text = "gemini-3.5-flash-lite";
                }
                else
                {
                    if (endpointInput.Text.IndexOf("generativelanguage.googleapis.com", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        String.IsNullOrWhiteSpace(endpointInput.Text))
                        endpointInput.Text = "https://api.openai.com/v1/chat/completions";
                    if (modelInput.Text == "gemini-3.5-flash-lite" || modelInput.Text == "gemini-2.5-flash" || String.IsNullOrWhiteSpace(modelInput.Text))
                        modelInput.Text = "gpt-4o-mini";
                }
            };

            bridgeToggleBtn.Click += delegate
            {
                ToggleStudyBridge(bridgeToggleBtn, bridgeTokenBox);
            };

            copyTokenBtn.Click += delegate
            {
                if (studyBridgeServer == null || !studyBridgeServer.IsRunning)
                {
                    SetStudyStatus("Hãy bật cầu nối Chrome trước để tạo Token phiên.");
                    return;
                }
                try
                {
                    Clipboard.SetText(studyBridgeServer.AuthToken);
                    SetStudyStatus("Đã sao chép Token phiên vào Clipboard. Dán vào popup SATW Chrome Bridge.");
                }
                catch (Exception ex)
                {
                    SetStudyStatus("Không thể ghi Clipboard: " + ex.Message);
                }
            };

            pasteClipBtn.Click += delegate
            {
                ClipboardCaptureResult clip = ScreenCaptureService.ReadClipboard();
                if (!clip.HasText && !clip.HasImage)
                {
                    SetStudyStatus("Clipboard hiện không có văn bản hay hình ảnh.");
                    return;
                }
                currentStudyCapture = new StudyCapturePayload
                {
                    SourceKind = clip.HasImage ? "ClipboardImage" : "ClipboardText",
                    PlatformId = "desktop",
                    RawText = clip.HasText ? clip.Text : "",
                    ImagePngBytes = clip.HasImage ? clip.ImagePngBytes : null
                };
                if (clip.HasText) Get<TextBox>("StudyInputTextBox").Text = clip.Text;
                UpdateStudyInputSummary();
                SetStudyStatus("Đã lấy dữ liệu từ Clipboard.");
            };

            snipBtn.Click += delegate
            {
                byte[] png = ScreenCaptureService.CaptureRegionInteractive(view);
                if (png == null || png.Length == 0)
                {
                    SetStudyStatus("Đã hủy chụp vùng màn hình.");
                    return;
                }
                if (currentStudyCapture == null) currentStudyCapture = new StudyCapturePayload();
                currentStudyCapture.SourceKind = "ScreenSnip";
                currentStudyCapture.ImagePngBytes = png;
                if (String.IsNullOrWhiteSpace(currentStudyCapture.PlatformId))
                    currentStudyCapture.PlatformId = "desktop";
                UpdateStudyInputSummary();
                SetStudyStatus("Đã chụp vùng màn hình (" + (png.Length / 1024) + " KB PNG). Bấm 'Giải bằng AI / Kho'.");
            };

            clearBtn.Click += delegate
            {
                currentStudyCapture = new StudyCapturePayload();
                currentStudySolveResult = null;
                Get<TextBox>("StudyInputTextBox").Text = "";
                Get<ListBox>("StudyResultsList").Items.Clear();
                UpdateStudyInputSummary();
                SetStudyStatus("Đã xóa dữ liệu đầu vào và kết quả cũ.");
            };

            solveBtn.Click += async delegate
            {
                await RunStudySolveAsync();
            };

            sendFillBtn.Click += delegate
            {
                SendFillCommandToBridge();
            };

            copyAnsBtn.Click += delegate
            {
                if (currentStudySolveResult == null || currentStudySolveResult.Items.Count == 0)
                {
                    SetStudyStatus("Chưa có đáp án để sao chép.");
                    return;
                }
                var sb = new StringBuilder();
                for (int i = 0; i < currentStudySolveResult.Items.Count; i++)
                {
                    StudySolvedItem it = currentStudySolveResult.Items[i];
                    sb.AppendLine(it.QuestionId + ": " + it.PrimaryAnswerText);
                }
                try
                {
                    Clipboard.SetText(sb.ToString().Trim());
                    SetStudyStatus("Đã sao chép toàn bộ đáp án vào Clipboard.");
                }
                catch (Exception ex)
                {
                    SetStudyStatus("Không thể sao chép đáp án: " + ex.Message);
                }
            };
        }

        void ToggleStudyBridge(Button toggleBtn, TextBox tokenBox)
        {
            if (studyBridgeServer != null && studyBridgeServer.IsRunning)
            {
                DisposeStudyBridge();
                toggleBtn.Content = "Bật cầu nối Chrome (127.0.0.1:17890)";
                if (tokenBox != null) tokenBox.Text = "";
                SetStudyStatus("Đã dừng cầu nối Chrome cục bộ.");
                return;
            }

            try
            {
                studyBridgeServer = new LocalBridgeServer(LocalBridgeServer.DefaultPort);
                studyBridgeServer.CaptureReceived += delegate(StudyCapturePayload payload)
                {
                    view.Dispatcher.BeginInvoke((Action)delegate
                    {
                        currentStudyCapture = payload ?? new StudyCapturePayload();
                        var sb = new StringBuilder();
                        if (currentStudyCapture.Questions.Count > 0)
                        {
                            for (int i = 0; i < currentStudyCapture.Questions.Count; i++)
                            {
                                StudyQuestionItem q = currentStudyCapture.Questions[i];
                                sb.AppendLine("[" + q.QuestionId + "] " + q.QuestionText);
                                for (int j = 0; j < q.Options.Count; j++)
                                    sb.AppendLine("   - " + q.Options[j].Label + ": " + q.Options[j].Text);
                            }
                        }
                        else if (!String.IsNullOrWhiteSpace(currentStudyCapture.RawText))
                        {
                            sb.Append(currentStudyCapture.RawText);
                        }
                        Get<TextBox>("StudyInputTextBox").Text = sb.ToString().Trim();
                        UpdateStudyInputSummary();
                        SetStudyStatus("Đã nhận " + currentStudyCapture.Questions.Count + " câu hỏi từ Chrome (" + currentStudyCapture.PlatformId + ").");
                    });
                };
                studyBridgeServer.FillReportReceived += delegate(StudyFillReport report)
                {
                    view.Dispatcher.BeginInvoke((Action)delegate
                    {
                        if (report == null) return;
                        string msg = "Chrome báo cáo: đã điền " + report.FilledCount + "/" + report.TotalCount + " câu.";
                        if (report.Submitted) msg += " ĐÃ TỰ NỘP BÀI (Auto).";
                        if (!String.IsNullOrWhiteSpace(report.BlockedReason)) msg += " Bị chặn: " + report.BlockedReason;
                        SetStudyStatus(msg);
                    });
                };
                studyBridgeServer.Start();
                toggleBtn.Content = "Tắt cầu nối Chrome (đang chạy)";
                if (tokenBox != null) tokenBox.Text = studyBridgeServer.AuthToken;
                SetStudyStatus("Cầu nối Chrome đã bật tại " + studyBridgeServer.BaseUrl + " · Hãy chép Token dán vào Extension.");
            }
            catch (Exception ex)
            {
                DisposeStudyBridge();
                SetStudyStatus("Không thể bật cầu nối Chrome trên cổng 17890: " + ex.Message);
            }
        }

        void DisposeStudyBridge()
        {
            if (studyBridgeServer != null)
            {
                try { studyBridgeServer.Dispose(); }
                catch { }
                studyBridgeServer = null;
            }
        }

        void UpdateStudyInputSummary()
        {
            var summary = Get<TextBlock>("StudyInputSummary");
            if (summary == null) return;
            var parts = new List<string>();
            if (currentStudyCapture != null)
            {
                if (!String.IsNullOrWhiteSpace(currentStudyCapture.SourceKind))
                    parts.Add("Nguồn: " + currentStudyCapture.SourceKind);
                if (!String.IsNullOrWhiteSpace(currentStudyCapture.PlatformId))
                    parts.Add("Nền tảng: " + currentStudyCapture.PlatformId);
                if (currentStudyCapture.Questions != null && currentStudyCapture.Questions.Count > 0)
                    parts.Add("Số câu DOM: " + currentStudyCapture.Questions.Count);
                if (currentStudyCapture.ImagePngBytes != null && currentStudyCapture.ImagePngBytes.Length > 0)
                    parts.Add("Ảnh PNG: " + Math.Max(1, currentStudyCapture.ImagePngBytes.Length / 1024) + " KB");
            }
            summary.Text = parts.Count > 0
                ? String.Join("  |  ", parts.ToArray())
                : "Chưa có dữ liệu đầu vào. Hãy copy bài tập, chụp màn hình hoặc gửi từ Chrome Extension.";
        }

        async Task RunStudySolveAsync()
        {
            if (studyBusy) return;
            studyBusy = true;
            var solveBtn = Btn("StudySolveButton");
            if (solveBtn != null) solveBtn.IsEnabled = false;

            try
            {
                string typedText = Get<TextBox>("StudyInputTextBox").Text ?? "";
                if (currentStudyCapture == null) currentStudyCapture = new StudyCapturePayload();
                if (!String.IsNullOrWhiteSpace(typedText))
                    currentStudyCapture.RawText = typedText.Trim();

                bool hasAnyInput = (currentStudyCapture.Questions != null && currentStudyCapture.Questions.Count > 0) ||
                    !String.IsNullOrWhiteSpace(currentStudyCapture.RawText) ||
                    (currentStudyCapture.ImagePngBytes != null && currentStudyCapture.ImagePngBytes.Length > 0);

                if (!hasAnyInput)
                {
                    SetStudyStatus("Chưa có văn bản, ảnh hay câu hỏi DOM nào để giải.");
                    return;
                }

                AiStrategy strategy = ReadSelectedStrategy();
                SubmitMode submitMode = ReadSelectedSubmitMode();
                string[] allowedPlatforms = ParseAllowedPlatforms(Get<TextBox>("StudyAllowedPlatformsInput").Text);

                var orchestrator = new StudyAssistantOrchestrator(knowledgeStore);
                SetStudyStatus(strategy == AiStrategy.KnowledgeOnly
                    ? "Đang tra cứu Kho kiến thức ngoại tuyến..."
                    : "Đang gửi yêu cầu tới AI API...");

                Func<string, string, byte[], CancellationToken, Task<string>> invoker = null;
                if (strategy != AiStrategy.KnowledgeOnly)
                {
                    if (onlinePolicy.Mode != OnlineMode.Online)
                    {
                        SetStudyStatus("Chế độ Trực tuyến đang TẮT (FR-19). Hãy bật Online ở tab SCR-06 hoặc chuyển sang chiến lược Knowledge Only.");
                        return;
                    }

                    string endpoint = (Get<TextBox>("StudyEndpointInput").Text ?? "").Trim();
                    string model = (Get<TextBox>("StudyModelInput").Text ?? "").Trim();
                    string apiKey = Get<PasswordBox>("StudyApiKeyInput").Password ?? "";
                    bool allowImage = Get<CheckBox>("StudyAllowScreenshotCheck").IsChecked == true;
                    AiApiFormat apiFormat = Get<ComboBox>("StudyApiFormatBox").SelectedIndex == 0
                        ? AiApiFormat.Gemini
                        : AiApiFormat.OpenAiCompatible;

                    if (String.IsNullOrWhiteSpace(apiKey))
                    {
                        SetStudyStatus("Vui lòng nhập API Key của nhà cung cấp AI (Gemini hoặc OpenAI-compatible).");
                        return;
                    }

                    var allowedData = new List<DataClass> { DataClass.Text };
                    if (allowImage) allowedData.Add(DataClass.Screenshot);
                    var scope = new MachineScope
                    {
                        Allowed = true,
                        AllowProposal = true,
                        AllowedData = allowedData.ToArray()
                    };

                    var providerCfg = new AiProviderConfig
                    {
                        ProviderId = apiFormat == AiApiFormat.Gemini ? "gemini-api" : "openai-compatible",
                        EndpointUrl = endpoint,
                        Model = model,
                        ApiKey = apiKey,
                        ApiFormat = apiFormat,
                        IsFreeTier = profileConfig != null && profileConfig.ApiBudgetLimit <= 0m,
                        EstimatedCostPerCall = profileConfig != null && profileConfig.ApiBudgetLimit > 0m ? 0.01m : 0m
                    };

                    var router = new ProviderRouter(onlinePolicy, profileConfig != null ? profileConfig.ApiBudgetLimit : 0m);
                    var client = new OnlineAiHttpClient(onlinePolicy, router);
                    invoker = delegate(string sys, string usr, byte[] img, CancellationToken ct)
                    {
                        return client.SendMultimodalAsync(providerCfg, scope, sys, usr, img, ct);
                    };
                }

                currentStudySolveResult = await orchestrator.SolveAsync(
                    currentStudyCapture,
                    strategy,
                    submitMode,
                    allowedPlatforms,
                    invoker,
                    CancellationToken.None);

                RenderStudyResults(currentStudySolveResult);
                SetStudyStatus(currentStudySolveResult.GuardMessage);
            }
            catch (Exception ex)
            {
                SetStudyStatus("Lỗi xử lý M10: " + ex.Message);
            }
            finally
            {
                studyBusy = false;
                if (solveBtn != null) solveBtn.IsEnabled = true;
            }
        }

        void SendFillCommandToBridge()
        {
            if (currentStudySolveResult == null || currentStudySolveResult.Items.Count == 0)
            {
                SetStudyStatus("Chưa có kết quả giải để gửi sang Chrome.");
                return;
            }
            if (currentStudySolveResult.RequestedMode == SubmitMode.Suggest)
            {
                SetStudyStatus("Đang ở chế độ Suggest (chỉ gợi ý). Chuyển sang Manual hoặc Auto để gửi lệnh điền.");
                return;
            }
            if (studyBridgeServer == null || !studyBridgeServer.IsRunning)
            {
                SetStudyStatus("Cầu nối Chrome chưa bật. Hãy bấm 'Bật cầu nối Chrome' trước.");
                return;
            }

            StudyFillCommand cmd = StudyAssistantOrchestrator.CreateFillCommand(currentStudySolveResult);
            if (cmd.Items.Count == 0)
            {
                SetStudyStatus("Không có câu nào ở trạng thái đã xác định đáp án để điền.");
                return;
            }

            studyBridgeServer.EnqueueFillCommand(cmd);
            SetStudyStatus(
                "Đã xếp lệnh điền " + cmd.Items.Count + " câu (Chế độ: " + cmd.Mode +
                (cmd.AllowSubmit ? " · ĐƯỢC PHÉP TỰ NỘP" : " · DỪNG CHỜ KIỂM TRA") +
                "). Bấm 'Nhận & Điền đáp án' trên popup Chrome Extension.");
        }

        void RenderStudyResults(StudySolveResult res)
        {
            var list = Get<ListBox>("StudyResultsList");
            if (list == null) return;
            list.Items.Clear();
            if (res == null) return;
            for (int i = 0; i < res.Items.Count; i++)
            {
                StudySolvedItem it = res.Items[i];
                string line = "[" + it.QuestionId + "] (" + it.Source + " · " + it.ResolutionState + ") Đáp án: " +
                    (String.IsNullOrWhiteSpace(it.PrimaryAnswerText) ? "(Chưa có)" : it.PrimaryAnswerText);
                if (!String.IsNullOrWhiteSpace(it.Explanation))
                    line += " — " + it.Explanation;
                else if (!String.IsNullOrWhiteSpace(it.StatusNote))
                    line += " — " + it.StatusNote;
                list.Items.Add(line);
            }
        }

        AiStrategy ReadSelectedStrategy()
        {
            var box = Get<ComboBox>("StudyStrategyBox");
            if (box == null) return AiStrategy.AiFirst;
            if (box.SelectedIndex == 1) return AiStrategy.AiVerify;
            if (box.SelectedIndex == 2) return AiStrategy.KnowledgeOnly;
            return AiStrategy.AiFirst;
        }

        SubmitMode ReadSelectedSubmitMode()
        {
            var box = Get<ComboBox>("StudySubmitModeBox");
            if (box == null) return SubmitMode.Manual;
            if (box.SelectedIndex == 1) return SubmitMode.Auto;
            if (box.SelectedIndex == 2) return SubmitMode.Suggest;
            return SubmitMode.Manual;
        }

        static string[] ParseAllowedPlatforms(string raw)
        {
            var list = new List<string>();
            if (String.IsNullOrWhiteSpace(raw)) return list.ToArray();
            string[] parts = raw.Split(new char[] { ',', ';', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < parts.Length; i++)
            {
                string trimmed = parts[i].Trim();
                if (!String.IsNullOrEmpty(trimmed)) list.Add(trimmed);
            }
            return list.ToArray();
        }

        void SetStudyStatus(string msg)
        {
            var tb = Get<TextBlock>("StudyStatusText");
            if (tb != null) tb.Text = msg;
        }
    }
}
