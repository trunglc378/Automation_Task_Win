using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Threading;
using Microsoft.Win32;
using Automation.Domain;
using Automation.Application;
using Automation.Infrastructure;

namespace Automation.Bootstrap
{
    public sealed class Desktop
    {
        readonly Window view;
        readonly string dataDirectory;
        readonly string backupDirectory;
        readonly string operationalDbPath;
        readonly DesktopLease desktopLease = new DesktopLease();
        readonly WindowsInputAdapter inputAdapter = new WindowsInputAdapter();
        readonly WindowsGlobalInputHook globalHook = new WindowsGlobalInputHook();
        readonly WorkflowCatalog workflowCatalog;
        readonly WorkflowRecorder workflowRecorder = new WorkflowRecorder();
        readonly OnlinePolicy onlinePolicy = new OnlinePolicy();
        readonly AiPlanService aiPlanService = new AiPlanService();
        readonly PlanValidator planValidator = new PlanValidator();
        readonly OpenXmlDocumentReader documentReader = new OpenXmlDocumentReader();
        readonly DocumentIntake documentIntake = new DocumentIntake();
        readonly TesseractOcrEngine ocrEngine = new TesseractOcrEngine();
        readonly TaskSchedulerService taskSchedulerService;
        readonly ProfileStore profileStore;
        readonly BackupService backupService = new BackupService();
        readonly List<WorkflowMetadata> catalogItems = new List<WorkflowMetadata>();
        readonly List<PersonalTask> personalTasks = new List<PersonalTask>();

        KnowledgeStore knowledgeStore = new KnowledgeStore();
        RunRepository operationalRunRepository;
        SqliteV2Store sqliteV2Store;
        UserProfileConfig profileConfig;
        DesktopLeaseToken activeLease;
        AiPlan currentAiPlan;
        DispatcherTimer schedulerTimer;
        string currentDocPath;
        string[] files = new string[0];
        string id, output;
        ExecutionCoordinator coordinator;
        bool busy;
        long seq = -1;

        const string UpgradeV2Sql =
            "PRAGMA foreign_keys = ON;\n" +
            "BEGIN IMMEDIATE;\n" +
            "CREATE TABLE personal_task (\n" +
            " id TEXT PRIMARY KEY NOT NULL, workflow_id TEXT REFERENCES workflow(id),\n" +
            " title TEXT NOT NULL CHECK(length(trim(title))>0), due_at TEXT,\n" +
            " trigger_kind TEXT NOT NULL CHECK(trigger_kind IN ('MANUAL','TIME','FILE')),\n" +
            " trigger_value TEXT, needs_ui INTEGER NOT NULL CHECK(needs_ui IN (0,1)),\n" +
            " CHECK(trigger_kind='MANUAL' OR length(trim(coalesce(trigger_value,'')))>0)\n" +
            ");\n" +
            "CREATE INDEX ix_task_due ON personal_task(due_at);\n" +
            "CREATE TABLE task_run (\n" +
            " task_id TEXT NOT NULL REFERENCES personal_task(id),\n" +
            " occurrence TEXT NOT NULL, run_id TEXT NOT NULL UNIQUE REFERENCES run(id),\n" +
            " PRIMARY KEY(task_id,occurrence)\n" +
            ");\n" +
            "CREATE TABLE knowledge_entry (\n" +
            " question_key TEXT NOT NULL, source_ref TEXT NOT NULL, revision INTEGER NOT NULL CHECK(revision>0),\n" +
            " answer TEXT NOT NULL, verified INTEGER NOT NULL CHECK(verified IN (0,1)),\n" +
            " PRIMARY KEY(question_key,source_ref,revision)\n" +
            ");\n" +
            "CREATE TABLE report_draft (\n" +
            " id TEXT PRIMARY KEY NOT NULL, period_key TEXT NOT NULL, unit TEXT NOT NULL,\n" +
            " template_version TEXT NOT NULL\n" +
            ");\n" +
            "CREATE TABLE report_source (\n" +
            " draft_id TEXT NOT NULL REFERENCES report_draft(id), source_key TEXT NOT NULL,\n" +
            " record_id TEXT NOT NULL REFERENCES record(id), metric TEXT NOT NULL,\n" +
            " PRIMARY KEY(draft_id,metric,source_key)\n" +
            ");\n" +
            "CREATE INDEX ix_report_record ON report_source(record_id);\n" +
            "CREATE TABLE review_hold (\n" +
            " record_id TEXT PRIMARY KEY NOT NULL REFERENCES record(id),\n" +
            " reason TEXT NOT NULL, created_at TEXT NOT NULL\n" +
            ");\n" +
            "PRAGMA user_version = 2;\n" +
            "COMMIT;\n";

        T Get<T>(string name) where T : class { return (T)view.FindName(name); }
        Button Btn(string name) { return Get<Button>(name); }
        void Status(string value) { Get<TextBlock>("Status").Text = value; }
        public Window View { get { return view; } }

        [STAThread]
        public static void Main()
        {
            var app = new System.Windows.Application();
            app.Run(new Desktop().View);
        }

        public Desktop()
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string appRoot = Path.Combine(localAppData, "SATW");
            dataDirectory = Path.Combine(appRoot, "data");
            backupDirectory = Path.Combine(appRoot, "backups", "latest");
            operationalDbPath = Path.Combine(dataDirectory, "satw.db");
            Directory.CreateDirectory(dataDirectory);

            profileStore = new ProfileStore(dataDirectory);
            profileConfig = profileStore.Load();
            workflowCatalog = new WorkflowCatalog(Path.Combine(dataDirectory, "workflows"));
            taskSchedulerService = new TaskSchedulerService(delegate { return true; });
            InitializeOperationalStore();
            LoadPersistedKnowledge();

            using (var stream = typeof(Desktop).Assembly.GetManifestResourceStream("WorkflowsView.xaml"))
                view = (Window)XamlReader.Load(stream);

            BindBatchTab();
            BindWorkflowAndRecordTab();
            BindOnlinePolicyTab();
            BindDocumentTab();
            BindKnowledgeTab();
            BindBackupTab();
            CheckUnfinishedRunRecovery();

            view.Closing += delegate(object sender, System.ComponentModel.CancelEventArgs e)
            {
                e.Cancel = busy;
                if (busy) Status("Hãy dừng lượt chạy trước khi đóng.");
            };
            view.Closed += delegate
            {
                if (schedulerTimer != null)
                {
                    schedulerTimer.Stop();
                    schedulerTimer = null;
                }
                try { globalHook.Dispose(); }
                catch (Exception) { }
                if (workflowRecorder.IsRecording) workflowRecorder.Stop();
                ReleaseActiveLease();
            };
        }

        void BindBatchTab()
        {
            Btn("Choose").Click += delegate
            {
                var dialog = new OpenFileDialog { Filter = "Văn bản UTF-8|*.txt", Multiselect = true };
                if (dialog.ShowDialog(view) != true) return;
                files = dialog.FileNames.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
                Get<ListBox>("Items").ItemsSource = files;
                Get<TextBlock>("Summary").Text = files.Length + " tệp đã chọn";
                Get<ProgressBar>("Progress").Value = 0;
                Status("Sẵn sàng. Mỗi tệp tối đa 16 MiB.");
            };
            Btn("Save").Click += delegate { Config(true); };
            Btn("Open").Click += delegate { Config(false); };
            Btn("Start").Click += async delegate { await Start(); };
            Btn("Pause").Click += async delegate { await ControlRun("pause"); };
            Btn("Resume").Click += async delegate { await ControlRun("resume"); };
            Btn("Stop").Click += async delegate { await ControlRun("stop"); };
        }

        void BindWorkflowAndRecordTab()
        {
            globalHook.InputCaptured += OnGlobalInputCaptured;
            globalHook.EmergencyStopRequested += OnGlobalEmergencyStopRequested;
            globalHook.LastCapturedKeyRevoked += delegate { workflowRecorder.RemoveLastNonSensitiveAction(); };

            RefreshCatalogList();
            Btn("RecordToggle").Click += delegate
            {
                try
                {
                    if (!workflowRecorder.IsRecording)
                    {
                        string target = (Get<TextBox>("RecordTarget").Text ?? "").Trim();
                        if (String.IsNullOrWhiteSpace(target))
                        {
                            Get<TextBlock>("RecordStatus").Text = "Nhập tên cửa sổ đích trước khi bắt đầu ghi.";
                            return;
                        }
                        if (!TryAcquireLease("recorder"))
                        {
                            Get<TextBlock>("RecordStatus").Text = "Không thể ghi vì tác vụ khác đang giữ quyền điều khiển máy tính.";
                            return;
                        }
                        workflowRecorder.Start(target);
                        globalHook.Start(target);
                        Btn("RecordToggle").Content = "Dừng ghi & Lưu";
                        Get<TextBlock>("RecordStatus").Text = "Đang ghi cửa sổ đích: " + target + " (0 bước · nhấn Ctrl+Shift+F12 để dừng khẩn cấp; không lưu mật khẩu/trường nhạy cảm).";
                    }
                    else
                    {
                        string target = workflowRecorder.TargetWindowTitle;
                        globalHook.Stop();
                        workflowRecorder.Stop();
                        ReleaseActiveLease();
                        WorkflowDefinition def = workflowRecorder.ToWorkflowDefinition(target);
                        var metadata = new WorkflowMetadata
                        {
                            Id = Guid.NewGuid().ToString("N"),
                            Name = "Quy trình - " + target,
                            Description = "Ghi lúc " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
                            Steps = new List<Step>(def.Steps)
                        };
                        workflowCatalog.Save(metadata);
                        RefreshCatalogList();
                        Btn("RecordToggle").Content = "Bắt đầu ghi";
                        Get<TextBlock>("RecordStatus").Text = "Đã lưu quy trình \"" + metadata.Name + "\" (" + metadata.Steps.Count + " bước).";
                    }
                }
                catch (Exception e)
                {
                    try { globalHook.Stop(); }
                    catch (Exception) { }
                    if (workflowRecorder.IsRecording) workflowRecorder.Stop();
                    ReleaseActiveLease();
                    Btn("RecordToggle").Content = "Bắt đầu ghi";
                    Get<TextBlock>("RecordStatus").Text = "Lỗi ghi/lưu quy trình (" + e.GetType().Name + "): " + e.Message;
                }
            };

            Button replayBtn = Btn("ReplayWorkflowButton");
            if (replayBtn != null)
            {
                replayBtn.Click += async delegate
                {
                    await ReplaySelectedWorkflowAsync();
                };
            }

            Button deleteBtn = Btn("DeleteWorkflowButton");
            if (deleteBtn != null)
            {
                deleteBtn.Click += delegate
                {
                    try
                    {
                        ListBox list = Get<ListBox>("CatalogList");
                        int idx = list != null ? list.SelectedIndex : -1;
                        if (idx < 0 || idx >= catalogItems.Count)
                        {
                            Get<TextBlock>("RecordStatus").Text = "Vui lòng chọn một quy trình trong danh mục để xóa.";
                            return;
                        }

                        WorkflowMetadata selected = catalogItems[idx];
                        MessageBoxResult confirm = MessageBox.Show(
                            view,
                            "Bạn có chắc chắn muốn xóa quy trình \"" + selected.Name + "\" khỏi danh mục cục bộ không?",
                            "Xác nhận xóa quy trình",
                            MessageBoxButton.YesNo,
                            MessageBoxImage.Warning);

                        if (confirm != MessageBoxResult.Yes)
                        {
                            Get<TextBlock>("RecordStatus").Text = "Đã hủy xóa quy trình \"" + selected.Name + "\".";
                            return;
                        }

                        bool deleted = workflowCatalog.Delete(selected.Id);
                        RefreshCatalogList();
                        Get<TextBlock>("RecordStatus").Text = deleted
                            ? "Đã xóa quy trình \"" + selected.Name + "\"."
                            : "Không tìm thấy tệp quy trình để xóa: \"" + selected.Name + "\".";
                    }
                    catch (Exception e)
                    {
                        Get<TextBlock>("RecordStatus").Text = "Xóa quy trình thất bại (" + e.GetType().Name + "): " + e.Message;
                    }
                };
            }
        }

        void OnGlobalInputCaptured(CapturedInputEvent evt)
        {
            if (evt == null || !workflowRecorder.IsRecording) return;

            if (evt.IsSensitiveField)
            {
                int safeCount = CountNonSensitiveRecordedSteps();
                view.Dispatcher.BeginInvoke(new Action(delegate
                {
                    if (!workflowRecorder.IsRecording) return;
                    Get<TextBlock>("RecordStatus").Text = String.Format(
                        "Đang ghi cửa sổ đích: {0} ({1} bước · đã bỏ qua trường nhạy cảm · Ctrl+Shift+F12 để dừng khẩn cấp).",
                        workflowRecorder.TargetWindowTitle, safeCount);
                }));
                return;
            }

            string targetTitle = workflowRecorder.TargetWindowTitle ?? "";
            string capturedTitle = evt.WindowTitle ?? "";
            string effectiveTitle = (!String.IsNullOrEmpty(targetTitle) &&
                capturedTitle.IndexOf(targetTitle, StringComparison.OrdinalIgnoreCase) >= 0)
                ? targetTitle
                : capturedTitle;

            RecordedActionKind kind = ParseRecordedActionKind(evt.ActionType);
            bool captured = workflowRecorder.TryCapture(kind, effectiveTitle, evt.TargetHint ?? "", evt.Value ?? "", false);
            if (captured)
            {
                int stepCount = CountNonSensitiveRecordedSteps();
                view.Dispatcher.BeginInvoke(new Action(delegate
                {
                    if (!workflowRecorder.IsRecording) return;
                    Get<TextBlock>("RecordStatus").Text = String.Format(
                        "Đang ghi cửa sổ đích: {0} ({1} bước đã ghi · nhấn Ctrl+Shift+F12 để dừng khẩn cấp).",
                        workflowRecorder.TargetWindowTitle, stepCount);
                }));
            }
        }

        void OnGlobalEmergencyStopRequested()
        {
            try { globalHook.Stop(); }
            catch (Exception) { }
            if (workflowRecorder.IsRecording) workflowRecorder.Stop();
            try { inputAdapter.ReleaseAllHeldInputs(); }
            catch (Exception) { }
            ReleaseActiveLease();

            view.Dispatcher.BeginInvoke(new Action(delegate
            {
                Btn("RecordToggle").Content = "Bắt đầu ghi";
                Get<TextBlock>("RecordStatus").Text =
                    "Đã dừng khẩn cấp (Ctrl+Shift+F12): đã dừng ghi, nhả quyền điều khiển máy tính và giải phóng phím giữ.";
            }));
        }

        int CountNonSensitiveRecordedSteps()
        {
            IReadOnlyList<RecordedAction> actions = workflowRecorder.GetActions();
            int count = 0;
            for (int i = 0; i < actions.Count; i++)
            {
                if (!actions[i].IsSensitive) count++;
            }
            return count;
        }

        async Task ReplaySelectedWorkflowAsync()
        {
            ListBox list = Get<ListBox>("CatalogList");
            int idx = list != null ? list.SelectedIndex : -1;
            if (idx < 0 || idx >= catalogItems.Count)
            {
                Get<TextBlock>("RecordStatus").Text = "Vui lòng chọn một quy trình trong danh mục để chạy lại.";
                return;
            }

            WorkflowMetadata selected = catalogItems[idx];
            if (selected.Steps == null || selected.Steps.Count == 0)
            {
                Get<TextBlock>("RecordStatus").Text = "Quy trình \"" + selected.Name + "\" có 0 bước nên không có thao tác để phát lại.";
                return;
            }

            for (int i = 0; i < selected.Steps.Count; i++)
            {
                string stepVal = selected.Steps[i] != null ? (selected.Steps[i].ValueTemplate ?? "") : "";
                if (stepVal.StartsWith("VK_", StringComparison.OrdinalIgnoreCase))
                {
                    Get<TextBlock>("RecordStatus").Text =
                        "Quy trình \"" + selected.Name + "\" được ghi ở phiên bản cũ (chứa mã phím thô VK_...). Hãy bấm 'Xóa quy trình chọn' rồi ghi lại quy trình mới.";
                    return;
                }
            }

            string targetName = (selected.Steps[0].Target != null && !String.IsNullOrWhiteSpace(selected.Steps[0].Target.Application))
                ? selected.Steps[0].Target.Application
                : (Get<TextBox>("RecordTarget").Text ?? "").Trim();

            if (String.IsNullOrWhiteSpace(targetName))
            {
                Get<TextBlock>("RecordStatus").Text = "Không xác định được tên cửa sổ đích để phát lại quy trình.";
                return;
            }

            var probe = new WindowsTargetProbe();
            IReadOnlyList<MatchedWindowInfo> matches = probe.FindMatchingWindows(targetName);
            if (matches.Count == 0)
            {
                Get<TextBlock>("RecordStatus").Text = "Không tìm thấy cửa sổ đang mở khớp với \"" + targetName + "\". Hãy mở ứng dụng đích trước khi chạy lại.";
                return;
            }
            if (matches.Count > 1)
            {
                Get<TextBlock>("RecordStatus").Text = "Phát hiện " + matches.Count + " cửa sổ trùng tiêu đề \"" + targetName + "\" (AmbiguousTarget). Dừng an toàn để tránh phát nhầm.";
                return;
            }

            if (!TryAcquireLease("replay:" + selected.Id))
            {
                Get<TextBlock>("RecordStatus").Text = "Không thể phát lại vì tác vụ khác đang giữ quyền điều khiển máy tính.";
                return;
            }

            Button replayBtn = Btn("ReplayWorkflowButton");
            if (replayBtn != null) replayBtn.IsEnabled = false;
            try
            {
                MatchedWindowInfo targetWindow = matches[0];
                Get<TextBlock>("RecordStatus").Text = String.Format(
                    "Đang phát lại \"{0}\" ({1} bước) vào cửa sổ \"{2}\"...",
                    selected.Name, selected.Steps.Count, targetWindow.Title);

                inputAdapter.SetForegroundWindow(targetWindow.Handle);
                await Task.Delay(250);

                var targetRef = new WindowRef { Handle = targetWindow.Handle, ProcessId = targetWindow.ProcessId };
                int executed = 0;
                for (int i = 0; i < selected.Steps.Count; i++)
                {
                    Step step = selected.Steps[i];
                    if (step == null || step.Enabled == false) continue;

                    bool stillFocused = await probe.IsCurrentAsync(targetRef, selected.Id, step.Key, CancellationToken.None);
                    if (!stillFocused)
                    {
                        inputAdapter.ReleaseAllHeldInputs();
                        Get<TextBlock>("RecordStatus").Text = String.Format(
                            "Đã dừng phát lại ở bước {0}/{1} vì cửa sổ đích \"{2}\" mất tiêu điểm (focus).",
                            i + 1, selected.Steps.Count, targetWindow.Title);
                        return;
                    }

                    string selector = step.Target != null ? (step.Target.Selector ?? "") : "";
                    string val = step.ValueTemplate ?? "";

                    int clickX, clickY;
                    if (TryParsePointSelector(selector, out clickX, out clickY))
                    {
                        inputAdapter.ClickAt(clickX, clickY);
                    }
                    else if (!String.IsNullOrEmpty(val))
                    {
                        ReplayKeyOrText(val);
                    }

                    executed++;
                    await Task.Delay(90);
                }

                Get<TextBlock>("RecordStatus").Text = String.Format(
                    "Đã phát lại xong quy trình \"{0}\" ({1}/{2} bước) trên cửa sổ \"{3}\".",
                    selected.Name, executed, selected.Steps.Count, targetWindow.Title);
            }
            catch (Exception e)
            {
                inputAdapter.ReleaseAllHeldInputs();
                Get<TextBlock>("RecordStatus").Text = "Phát lại quy trình thất bại (" + e.GetType().Name + "): " + e.Message;
            }
            finally
            {
                ReleaseActiveLease();
                if (replayBtn != null) replayBtn.IsEnabled = true;
            }
        }

        void ReplayKeyOrText(string val)
        {
            if (String.Equals(val, "Enter", StringComparison.OrdinalIgnoreCase) ||
                String.Equals(val, "Return", StringComparison.OrdinalIgnoreCase))
            {
                inputAdapter.SendSpecialKey(0x0D);
            }
            else if (String.Equals(val, "Tab", StringComparison.OrdinalIgnoreCase))
            {
                inputAdapter.SendSpecialKey(0x09);
            }
            else if (String.Equals(val, "Back", StringComparison.OrdinalIgnoreCase) ||
                     String.Equals(val, "Backspace", StringComparison.OrdinalIgnoreCase))
            {
                inputAdapter.SendSpecialKey(0x08);
            }
            else if (String.Equals(val, "Space", StringComparison.OrdinalIgnoreCase))
            {
                inputAdapter.SendSpecialKey(0x20);
            }
            else if (String.Equals(val, "Delete", StringComparison.OrdinalIgnoreCase))
            {
                inputAdapter.SendSpecialKey(0x2E);
            }
            else if (val.StartsWith("VK_", StringComparison.OrdinalIgnoreCase))
            {
                // Ignore legacy raw virtual-key codes instead of typing literal "VK_..." text.
            }
            else if (val.Length == 1)
            {
                inputAdapter.SendUnicodeText(val);
            }
            else if (val.StartsWith("Key(", StringComparison.OrdinalIgnoreCase) && val.EndsWith(")") && val.Length == 6)
            {
                inputAdapter.SendUnicodeText(val.Substring(4, 1));
            }
            else
            {
                inputAdapter.SendUnicodeText(val);
            }
        }

        static bool TryParsePointSelector(string selector, out int x, out int y)
        {
            x = 0;
            y = 0;
            if (String.IsNullOrWhiteSpace(selector)) return false;
            if (!selector.StartsWith("Point(", StringComparison.OrdinalIgnoreCase) || !selector.EndsWith(")"))
                return false;
            string inner = selector.Substring(6, selector.Length - 7);
            string[] parts = inner.Split(',');
            if (parts.Length != 2) return false;
            return Int32.TryParse(parts[0].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out x) &&
                   Int32.TryParse(parts[1].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out y);
        }

        static RecordedActionKind ParseRecordedActionKind(string actionType)
        {
            if (String.IsNullOrWhiteSpace(actionType)) return RecordedActionKind.KeyPress;
            RecordedActionKind parsed;
            if (Enum.TryParse<RecordedActionKind>(actionType.Trim(), true, out parsed))
                return parsed;

            string lower = actionType.Trim().ToLowerInvariant();
            if (lower.Contains("double")) return RecordedActionKind.DoubleClick;
            if (lower.Contains("click") || lower.Contains("mouse")) return RecordedActionKind.Click;
            if (lower.Contains("type") || lower.Contains("text")) return RecordedActionKind.TypeText;
            if (lower.Contains("focus") || lower.Contains("window")) return RecordedActionKind.FocusWindow;
            return RecordedActionKind.KeyPress;
        }

        void RefreshCatalogList()
        {
            catalogItems.Clear();
            try
            {
                var workflows = new List<WorkflowMetadata>(workflowCatalog.ListAll());
                workflows.Sort(delegate(WorkflowMetadata a, WorkflowMetadata b)
                {
                    return DateTime.Compare(b.UpdatedUtc, a.UpdatedUtc);
                });
                var display = new List<string>();
                for (int i = 0; i < workflows.Count; i++)
                {
                    WorkflowMetadata wf = workflows[i];
                    catalogItems.Add(wf);
                    int stepCount = wf.Steps != null ? wf.Steps.Count : 0;
                    string timeLabel = wf.UpdatedUtc != DateTime.MinValue
                        ? wf.UpdatedUtc.ToLocalTime().ToString("HH:mm:ss", CultureInfo.InvariantCulture)
                        : "";
                    display.Add(String.IsNullOrEmpty(timeLabel)
                        ? String.Format("{0} ({1} bước)", wf.Name, stepCount)
                        : String.Format("{0} ({1} bước · {2})", wf.Name, stepCount, timeLabel));
                }
                ListBox list = Get<ListBox>("CatalogList");
                list.ItemsSource = display;
                if (display.Count > 0)
                    list.SelectedIndex = 0;
            }
            catch (Exception)
            {
                Get<ListBox>("CatalogList").ItemsSource = new string[0];
            }
        }

        void BindOnlinePolicyTab()
        {
            UpdateOnlinePolicyDisplay();
            Btn("OnlineToggle").Click += async delegate
            {
                try
                {
                    OnlineMode nextMode = onlinePolicy.Mode == OnlineMode.Offline ? OnlineMode.Online : OnlineMode.Offline;
                    await onlinePolicy.SetModeAsync(nextMode, CancellationToken.None);
                    profileConfig.OnlineEnabled = nextMode == OnlineMode.Online;
                    profileStore.Save(profileConfig);
                    UpdateOnlinePolicyDisplay();
                    if (currentAiPlan != null)
                        EvaluateAndRenderAiPlan(false);
                }
                catch (Exception e)
                {
                    Get<TextBlock>("OnlineStatus").Text = "Không thể chuyển chế độ Online (" + e.GetType().Name + ").";
                }
            };

            Button createPlanBtn = Btn("CreateSamplePlanButton");
            if (createPlanBtn != null)
            {
                createPlanBtn.Click += delegate
                {
                    currentAiPlan = new AiPlan
                    {
                        PlanId = "plan-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture),
                        ApprovedByUser = false,
                        RequiredDependencies = new List<string> { "local-reader" },
                        Steps = new List<AiPlanStep>
                        {
                            new AiPlanStep
                            {
                                Key = "doc-tai-lieu",
                                Description = "Đọc và trích xuất dữ liệu tài liệu cục bộ",
                                HasExternalEffect = false,
                                RequiresUserApproval = false,
                                RequiresOnlineApi = false
                            },
                            new AiPlanStep
                            {
                                Key = "goi-ai-tom-tat",
                                Description = "Gọi API AI tóm tắt và đề xuất phương án",
                                HasExternalEffect = false,
                                RequiresUserApproval = true,
                                RequiresOnlineApi = true
                            },
                            new AiPlanStep
                            {
                                Key = "xuat-ket-qua",
                                Description = "Lưu kết quả đã kiểm duyệt ra tệp đích",
                                HasExternalEffect = true,
                                RequiresUserApproval = true,
                                RequiresOnlineApi = false
                            }
                        }
                    };
                    aiPlanService.EvaluateForMode(currentAiPlan, onlinePolicy.Mode);
                    RenderAiPlanSteps();
                    Get<TextBlock>("AiPlanStatus").Text = String.Format(
                        "Đã tạo kế hoạch mẫu {0} (Chưa duyệt · Chế độ: {1}). Bấm 'Kiểm tra' hoặc 'Duyệt kế hoạch'.",
                        currentAiPlan.PlanId,
                        onlinePolicy.Mode == OnlineMode.Online ? "Online" : "Offline");
                };
            }

            Button evalPlanBtn = Btn("EvaluatePlanButton");
            if (evalPlanBtn != null)
            {
                evalPlanBtn.Click += delegate
                {
                    EvaluateAndRenderAiPlan(false);
                };
            }

            Button approvePlanBtn = Btn("ApprovePlanButton");
            if (approvePlanBtn != null)
            {
                approvePlanBtn.Click += delegate
                {
                    EvaluateAndRenderAiPlan(true);
                };
            }
        }

        void EvaluateAndRenderAiPlan(bool approve)
        {
            TextBlock statusBlock = Get<TextBlock>("AiPlanStatus");
            if (currentAiPlan == null)
            {
                if (statusBlock != null)
                    statusBlock.Text = "Chưa có kế hoạch AI. Hãy bấm 'Tạo kế hoạch mẫu' trước.";
                return;
            }

            if (approve)
                currentAiPlan.ApprovedByUser = true;

            aiPlanService.EvaluateForMode(currentAiPlan, onlinePolicy.Mode);
            Automation.Domain.ValidationResult validation = planValidator.ValidateForMode(
                currentAiPlan,
                new[] { "local-reader" },
                onlinePolicy.Mode);
            RenderAiPlanSteps();

            if (statusBlock != null)
            {
                string modeLabel = onlinePolicy.Mode == OnlineMode.Online ? "Online" : "Offline";
                string approvalLabel = currentAiPlan.ApprovedByUser ? "Đã duyệt" : "Chưa duyệt";
                statusBlock.Text = String.Format(
                    "Kế hoạch {0} ({1} · {2}): {3}",
                    currentAiPlan.PlanId,
                    modeLabel,
                    approvalLabel,
                    validation.IsValid ? "Hợp lệ, sẵn sàng thực thi." : validation.Message);
            }
        }

        void RenderAiPlanSteps()
        {
            ListBox list = Get<ListBox>("AiPlanStepsList");
            if (list == null) return;
            if (currentAiPlan == null || currentAiPlan.Steps == null)
            {
                list.ItemsSource = new string[0];
                return;
            }

            var lines = new List<string>();
            for (int i = 0; i < currentAiPlan.Steps.Count; i++)
            {
                AiPlanStep step = currentAiPlan.Steps[i];
                string apiTag = step.RequiresOnlineApi ? "API Online" : "Cục bộ";
                lines.Add(String.Format(
                    "[{0}] {1} ({2}) — {3} · {4}",
                    step.Status.ToString(),
                    step.Key,
                    apiTag,
                    step.Description ?? "",
                    step.StatusMessage ?? ""));
            }
            list.ItemsSource = lines;
        }

        void BindDocumentTab()
        {
            Button chooseBtn = Btn("ChooseDocButton");
            if (chooseBtn != null)
            {
                chooseBtn.Click += async delegate
                {
                    var dialog = new OpenFileDialog
                    {
                        Title = "Chọn tệp tài liệu (.docx hoặc .txt)",
                        Filter = "Tài liệu Word & Văn bản|*.docx;*.txt|Tài liệu Word (*.docx)|*.docx|Văn bản UTF-8 (*.txt)|*.txt",
                        CheckFileExists = true
                    };
                    if (dialog.ShowDialog(view) != true) return;

                    try
                    {
                        string selectedPath = dialog.FileName;
                        IReadOnlyList<PageText> pages = await documentReader.ReadTextAsync(
                            new DocumentRef { FilePath = selectedPath },
                            CancellationToken.None);

                        currentDocPath = selectedPath;
                        var sb = new StringBuilder();
                        for (int i = 0; i < pages.Count; i++)
                        {
                            if (pages.Count > 1)
                                sb.AppendLine("--- Trang " + pages[i].Page + " ---");
                            sb.AppendLine(pages[i].Text ?? "");
                        }
                        Get<TextBox>("DocPreviewBox").Text = sb.ToString().TrimEnd();
                        Get<TextBlock>("DocStatus").Text = String.Format(
                            "Đã đọc tệp \"{0}\" ({1} trang) bằng OpenXmlDocumentReader.",
                            Path.GetFileName(selectedPath),
                            pages.Count);
                    }
                    catch (Exception e)
                    {
                        Get<TextBlock>("DocStatus").Text = "Không thể đọc tài liệu (" + e.GetType().Name + "): " + e.Message;
                    }
                };
            }

            Button validateBtn = Btn("DocValidateButton");
            if (validateBtn != null)
            {
                validateBtn.Click += delegate
                {
                    try
                    {
                        string input = (Get<TextBox>("DocDateInput").Text ?? "").Trim();
                        string previewText = Get<TextBox>("DocPreviewBox").Text ?? "";
                        string candidate = input;
                        bool extractedByRegex = false;

                        if (!String.IsNullOrEmpty(input) && !String.IsNullOrWhiteSpace(previewText))
                        {
                            var patterns = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                            patterns["Ngay"] = input;
                            IReadOnlyDictionary<string, string> extracted = documentIntake.ExtractFields(previewText, patterns);
                            string matched;
                            if (extracted.TryGetValue("Ngay", out matched) && !String.IsNullOrWhiteSpace(matched))
                            {
                                candidate = matched;
                                extractedByRegex = !String.Equals(matched, input, StringComparison.Ordinal);
                            }
                        }

                        DateFieldValidationResult result = documentIntake.ValidateDateField("Ngay", candidate, currentDocPath);
                        string prefix = extractedByRegex ? ("Trích xuất theo Regex = \"" + candidate + "\" · ") : "";
                        if (result.Verified)
                        {
                            Get<TextBlock>("DocStatus").Text = String.Format(
                                "{0}Hợp lệ ({1} · Trạng thái: {2}).",
                                prefix, result.RawValue, result.State);
                        }
                        else
                        {
                            Get<TextBlock>("DocStatus").Text = String.Format(
                                "{0}Chưa hợp lệ ({1}): {2}",
                                prefix, result.State, result.Reason);
                        }
                    }
                    catch (ArgumentException e)
                    {
                        Get<TextBlock>("DocStatus").Text = "Biểu thức Regex không hợp lệ: " + e.Message;
                    }
                    catch (Exception e)
                    {
                        Get<TextBlock>("DocStatus").Text = "Kiểm tra ngày thất bại (" + e.GetType().Name + "): " + e.Message;
                    }
                };
            }

            Button ocrBtn = Btn("DocOcrCheckButton");
            if (ocrBtn != null)
            {
                ocrBtn.Click += delegate
                {
                    try
                    {
                        string exePath = ocrEngine.ResolveExecutablePath();
                        string tessdataDir = ocrEngine.ResolveTessdataDirectory(exePath, TesseractOcrEngine.DefaultLanguage);
                        Get<TextBlock>("DocStatus").Text = String.Format(
                            "Tesseract OCR sẵn sàng ({0}). Tệp thực thi: {1} · Thư mục tessdata: {2}",
                            TesseractOcrEngine.DefaultLanguage,
                            exePath,
                            tessdataDir);
                    }
                    catch (Exception e)
                    {
                        Get<TextBlock>("DocStatus").Text = "Tesseract OCR chưa sẵn sàng: " + e.Message;
                    }
                };
            }
        }

        void UpdateOnlinePolicyDisplay()
        {
            bool isOnline = onlinePolicy.Mode == OnlineMode.Online;
            Get<TextBlock>("OnlineStatus").Text = isOnline
                ? "Trạng thái: Trực tuyến (Online)"
                : "Trạng thái: Ngoại tuyến (Offline)";
            Get<TextBlock>("BudgetDisplay").Text = "Ngân sách API: " + profileConfig.ApiBudgetLimit.ToString(CultureInfo.InvariantCulture);
            Btn("OnlineToggle").Content = isOnline ? "Tắt Online (Về Ngoại tuyến)" : "Bật chế độ Online";
        }

        void InitializeOperationalStore()
        {
            operationalRunRepository = null;
            sqliteV2Store = null;
            try
            {
                string dir = LocalFilePath.Validate(dataDirectory, false);
                string dbPath = LocalFilePath.Validate(operationalDbPath, true);
                string schemaPath = Path.Combine(dir, "schema." + Guid.NewGuid().ToString("N") + ".sql");
                using (var src = typeof(Desktop).Assembly.GetManifestResourceStream("schema.sql"))
                using (var dst = new FileStream(schemaPath, FileMode.CreateNew, FileAccess.Write))
                {
                    src.CopyTo(dst);
                }
                try
                {
                    operationalRunRepository = new RunRepository(dbPath, schemaPath);
                }
                finally
                {
                    if (File.Exists(schemaPath)) File.Delete(schemaPath);
                }

                string version = SqliteSchemaMigrator.GetUserVersion(dbPath);
                if (version == "1")
                {
                    string upgradePath = Path.Combine(dir, "upgrade-v2." + Guid.NewGuid().ToString("N") + ".sql");
                    File.WriteAllText(upgradePath, UpgradeV2Sql, new UTF8Encoding(false));
                    try
                    {
                        SqliteSchemaMigrator.UpgradeV1ToV2(dbPath, upgradePath);
                    }
                    finally
                    {
                        if (File.Exists(upgradePath)) File.Delete(upgradePath);
                    }
                }

                sqliteV2Store = new SqliteV2Store(dbPath);
            }
            catch (Exception)
            {
                sqliteV2Store = null;
            }
        }

        void CheckUnfinishedRunRecovery()
        {
            if (operationalRunRepository == null || !File.Exists(operationalDbPath)) return;
            try
            {
                string pendingRunId = SqliteReadHelper.FindLatestUnfinishedRunId(operationalDbPath);
                if (String.IsNullOrWhiteSpace(pendingRunId)) return;

                RunSnapshot snapshot = operationalRunRepository.LoadRecoveryAsync(pendingRunId, CancellationToken.None).GetAwaiter().GetResult();
                if (snapshot == null) return;

                if (snapshot.State == RunState.Review)
                {
                    Status(String.Format(
                        "Phát hiện phiên chạy chưa hoàn tất cần đối chiếu (Mã phiên: {0} · Đã ghi: {1} · Lỗi: {2} · Chưa rõ: {3}). Hãy đối chiếu trước khi tiếp tục.",
                        snapshot.RunId, snapshot.Confirmed, snapshot.Failed, snapshot.Unknown));
                }
                else if (snapshot.State == RunState.Paused)
                {
                    Status(String.Format(
                        "Phát hiện phiên chạy đang tạm dừng (Mã phiên: {0} · Đã ghi: {1} · Lỗi: {2}). Bạn có thể tiếp tục hoặc đối chiếu lại phiên này.",
                        snapshot.RunId, snapshot.Confirmed, snapshot.Failed));
                }
                else if (snapshot.State == RunState.Running || snapshot.State == RunState.Ready)
                {
                    Status(String.Format(
                        "Phát hiện phiên chạy bị gián đoạn chưa hoàn tất (Mã phiên: {0} · Đã ghi: {1} · Lỗi: {2}). Vui lòng đối chiếu trước khi chạy lại.",
                        snapshot.RunId, snapshot.Confirmed, snapshot.Failed));
                }
            }
            catch (Exception)
            {
            }
        }

        void LoadPersistedKnowledge()
        {
            knowledgeStore = new KnowledgeStore();

            if (File.Exists(operationalDbPath))
            {
                try
                {
                    List<KnowledgeEntry> dbEntries = SqliteReadHelper.ListAllKnowledgeEntries(operationalDbPath);
                    for (int i = 0; i < dbEntries.Count; i++)
                    {
                        knowledgeStore.AddOrUpdate(dbEntries[i]);
                    }
                }
                catch (Exception)
                {
                }
            }

            string knowledgePath = Path.Combine(dataDirectory, "knowledge.txt");
            if (!File.Exists(knowledgePath)) return;
            try
            {
                int imported = knowledgeStore.ImportFromFile(knowledgePath);
                if (imported > 0 && sqliteV2Store != null)
                {
                    IReadOnlyList<KnowledgeEntry> all = knowledgeStore.Search("", false);
                    for (int i = 0; i < all.Count; i++)
                    {
                        sqliteV2Store.SaveKnowledgeEntry(all[i]);
                    }
                }
            }
            catch (Exception)
            {
            }
        }

        void RefreshKnowledgeResults(string query)
        {
            if (sqliteV2Store != null)
            {
                try
                {
                    if (!String.IsNullOrWhiteSpace(query))
                    {
                        IReadOnlyList<KnowledgeEntry> exact = sqliteV2Store.GetKnowledgeEntries(query.Trim());
                        for (int i = 0; i < exact.Count; i++)
                        {
                            knowledgeStore.AddOrUpdate(exact[i]);
                        }
                    }

                    List<KnowledgeEntry> allDb = SqliteReadHelper.ListAllKnowledgeEntries(operationalDbPath);
                    for (int i = 0; i < allDb.Count; i++)
                    {
                        knowledgeStore.AddOrUpdate(allDb[i]);
                    }
                }
                catch (Exception)
                {
                }
            }

            IReadOnlyList<KnowledgeEntry> results = knowledgeStore.Search(query, false);
            var lines = new List<string>();
            for (int i = 0; i < results.Count; i++)
            {
                KnowledgeEntry entry = results[i];
                string badge = entry.Verified ? "Đã xác minh" : "Chưa xác minh";
                lines.Add(String.Format("[{0}] {1} (v{2} · {3}): {4}", badge, entry.QuestionKey, entry.Revision, entry.SourceRef, entry.Answer));
            }
            if (lines.Count == 0)
                lines.Add("Không tìm thấy mục kiến thức phù hợp.");
            Get<ListBox>("KnowledgeResults").ItemsSource = lines;
        }

        void BindKnowledgeTab()
        {
            Btn("KnowledgeSearch").Click += delegate
            {
                RefreshKnowledgeResults(Get<TextBox>("KnowledgeQuery").Text);
            };

            Button saveBtn = Btn("KnowledgeSaveButton");
            if (saveBtn != null)
            {
                saveBtn.Click += delegate
                {
                    try
                    {
                        string questionKey = (Get<TextBox>("KnowledgeQuestionInput").Text ?? "").Trim();
                        string sourceRef = (Get<TextBox>("KnowledgeSourceInput").Text ?? "").Trim();
                        string answer = (Get<TextBox>("KnowledgeAnswerInput").Text ?? "").Trim();
                        bool verified = Get<CheckBox>("KnowledgeVerifiedCheck").IsChecked == true;

                        if (String.IsNullOrWhiteSpace(questionKey) || String.IsNullOrWhiteSpace(sourceRef) || String.IsNullOrWhiteSpace(answer))
                        {
                            Get<TextBlock>("KnowledgeStatus").Text = "Vui lòng nhập đầy đủ Khóa câu hỏi, Nguồn tham chiếu và Nội dung trả lời.";
                            return;
                        }

                        int nextRevision = 1;
                        if (sqliteV2Store != null)
                        {
                            IReadOnlyList<KnowledgeEntry> existing = sqliteV2Store.GetKnowledgeEntries(questionKey);
                            for (int i = 0; i < existing.Count; i++)
                            {
                                if (String.Equals(existing[i].SourceRef, sourceRef, StringComparison.OrdinalIgnoreCase) &&
                                    existing[i].Revision >= nextRevision)
                                {
                                    nextRevision = existing[i].Revision + 1;
                                }
                            }
                        }

                        var entry = new KnowledgeEntry
                        {
                            QuestionKey = questionKey,
                            SourceRef = sourceRef,
                            Revision = nextRevision,
                            Answer = answer,
                            Verified = verified
                        };

                        knowledgeStore.AddOrUpdate(entry);
                        if (sqliteV2Store != null)
                        {
                            sqliteV2Store.SaveKnowledgeEntry(entry);
                            Get<TextBlock>("KnowledgeStatus").Text = String.Format(
                                "Đã lưu mục kiến thức \"{0}\" (v{1}) vào bảng knowledge_entry (SQLite v2).",
                                entry.QuestionKey, entry.Revision);
                        }
                        else
                        {
                            Get<TextBlock>("KnowledgeStatus").Text = String.Format(
                                "Cảnh báo: SQLite v2 chưa sẵn sàng, chỉ lưu tạm \"{0}\" (v{1}) trong bộ nhớ phiên hiện tại.",
                                entry.QuestionKey, entry.Revision);
                        }
                        RefreshKnowledgeResults(Get<TextBox>("KnowledgeQuery").Text);
                    }
                    catch (Exception e)
                    {
                        Get<TextBlock>("KnowledgeStatus").Text = "Lưu mục kiến thức thất bại (" + e.GetType().Name + "): " + e.Message;
                    }
                };
            }

            RefreshKnowledgeResults("");
        }

        void BindBackupTab()
        {
            Btn("BackupButton").Click += delegate
            {
                try
                {
                    profileStore.Save(profileConfig);
                    string manifestPath = backupService.CreateBackup(dataDirectory, backupDirectory);
                    Get<TextBlock>("BackupStatus").Text = "Đã sao lưu thành công. Bảng kiểm SHA-256: " + manifestPath;
                }
                catch (Exception e)
                {
                    Get<TextBlock>("BackupStatus").Text = "Sao lưu thất bại (" + e.GetType().Name + "): " + e.Message;
                }
            };

            Btn("VerifyBackupButton").Click += delegate
            {
                try
                {
                    bool valid = backupService.VerifyBackup(backupDirectory);
                    Get<TextBlock>("BackupStatus").Text = valid
                        ? "Xác minh sao lưu hợp lệ (SHA-256 khớp): " + backupDirectory
                        : "Không tìm thấy bản sao lưu hợp lệ hoặc mã băm SHA-256 không khớp.";
                }
                catch (Exception e)
                {
                    Get<TextBlock>("BackupStatus").Text = "Xác minh sao lưu lỗi (" + e.GetType().Name + "): " + e.Message;
                }
            };

            Button restoreBtn = Btn("RestoreBackupButton");
            if (restoreBtn != null)
            {
                restoreBtn.Click += delegate
                {
                    if (busy)
                    {
                        Get<TextBlock>("BackupStatus").Text = "Hãy dừng lượt chạy hiện tại trước khi khôi phục sao lưu.";
                        return;
                    }

                    var dialog = new OpenFileDialog
                    {
                        Title = "Chọn tệp bảng kiểm bản sao lưu (backup.manifest hoặc manifest.sha256)",
                        Filter = "Bảng kiểm sao lưu (backup.manifest;*.sha256)|backup.manifest;*.sha256;*.manifest|Tất cả tệp (*.*)|*.*",
                        CheckFileExists = true
                    };
                    if (Directory.Exists(backupDirectory))
                        dialog.InitialDirectory = backupDirectory;
                    if (dialog.ShowDialog(view) != true) return;

                    try
                    {
                        string selectedBackupDir = LocalFilePath.Validate(Path.GetDirectoryName(dialog.FileName), false);
                        MessageBoxResult confirm = MessageBox.Show(
                            view,
                            "Khôi phục bản sao lưu từ:\n" + selectedBackupDir +
                            "\n\nThao tác này sẽ ghi đè dữ liệu hiện tại trong thư mục:\n" + dataDirectory +
                            "\n\nBạn có chắc chắn muốn tiếp tục không?",
                            "Xác nhận khôi phục sao lưu",
                            MessageBoxButton.YesNo,
                            MessageBoxImage.Warning);

                        if (confirm != MessageBoxResult.Yes)
                        {
                            Get<TextBlock>("BackupStatus").Text = "Đã hủy khôi phục sao lưu. Dữ liệu hiện tại được giữ nguyên.";
                            return;
                        }

                        backupService.RestoreBackup(selectedBackupDir, dataDirectory);
                        profileConfig = profileStore.Load();
                        InitializeOperationalStore();
                        LoadPersistedKnowledge();
                        RefreshCatalogList();
                        UpdateOnlinePolicyDisplay();
                        RefreshKnowledgeResults(Get<TextBox>("KnowledgeQuery").Text);
                        LoadAndRefreshPersonalTasks();
                        CheckUnfinishedRunRecovery();
                        Get<TextBlock>("BackupStatus").Text = "Đã khôi phục sao lưu thành công (đã xác minh SHA-256) từ: " + selectedBackupDir;
                    }
                    catch (InvalidDataException e)
                    {
                        Get<TextBlock>("BackupStatus").Text = "Khôi phục thất bại: bản sao lưu không hợp lệ hoặc sai mã băm SHA-256 (" + e.Message + ").";
                    }
                    catch (Exception e)
                    {
                        Get<TextBlock>("BackupStatus").Text = "Khôi phục sao lưu thất bại (" + e.GetType().Name + "): " + e.Message;
                    }
                };
            }

            BindPersonalTasksAndScheduler();
        }

        void BindPersonalTasksAndScheduler()
        {
            LoadAndRefreshPersonalTasks();

            Button addBtn = Btn("AddTaskButton");
            if (addBtn != null)
            {
                addBtn.Click += delegate
                {
                    try
                    {
                        string title = (Get<TextBox>("TaskTitleInput").Text ?? "").Trim();
                        string trigger = (Get<TextBox>("TaskTriggerInput").Text ?? "").Trim();
                        if (String.IsNullOrWhiteSpace(title))
                        {
                            Get<TextBlock>("SchedulerStatus").Text = "Vui lòng nhập tên việc cá nhân trước khi thêm.";
                            return;
                        }

                        TriggerKind kind = String.IsNullOrWhiteSpace(trigger) ? TriggerKind.Manual : TriggerKind.Time;
                        var task = new PersonalTask
                        {
                            Id = "task-" + Guid.NewGuid().ToString("N"),
                            Title = title,
                            DueAtUtc = DateTime.UtcNow.AddDays(1),
                            TriggerKind = kind,
                            TriggerValue = kind == TriggerKind.Manual ? null : trigger,
                            NeedsUi = false
                        };

                        taskSchedulerService.Register(task);
                        if (sqliteV2Store != null)
                        {
                            sqliteV2Store.SavePersonalTask(task);
                            LoadAndRefreshPersonalTasks();
                            Get<TextBlock>("SchedulerStatus").Text = String.Format(
                                "Đã lưu việc \"{0}\" (lịch: {1}) vào bảng personal_task (SQLite v2).",
                                task.Title,
                                task.TriggerValue ?? "Thủ công");
                        }
                        else
                        {
                            personalTasks.Add(task);
                            RenderPersonalTasksList();
                            Get<TextBlock>("SchedulerStatus").Text = String.Format(
                                "Cảnh báo: SQLite v2 chưa sẵn sàng, chỉ lưu tạm việc \"{0}\" trong phiên hiện tại.",
                                task.Title);
                        }
                        Get<TextBox>("TaskTitleInput").Text = "";
                    }
                    catch (Exception e)
                    {
                        Get<TextBlock>("SchedulerStatus").Text = "Thêm việc cá nhân thất bại (" + e.GetType().Name + "): " + e.Message;
                    }
                };
            }

            Button postponeBtn = Btn("PostponeTaskButton");
            if (postponeBtn != null)
            {
                postponeBtn.Click += delegate
                {
                    try
                    {
                        ListBox list = Get<ListBox>("PersonalTasksList");
                        int idx = list != null ? list.SelectedIndex : -1;
                        if (idx < 0 || idx >= personalTasks.Count)
                        {
                            Get<TextBlock>("SchedulerStatus").Text = "Vui lòng chọn một việc cá nhân trong danh sách để dời hạn.";
                            return;
                        }

                        PersonalTask selected = personalTasks[idx];
                        DateTime baseDue = selected.DueAtUtc.HasValue ? selected.DueAtUtc.Value : DateTime.UtcNow;
                        PersonalTask updated = taskSchedulerService.PostponePersonalDueDate(selected.Id, baseDue.AddDays(1));
                        if (sqliteV2Store != null)
                            sqliteV2Store.SavePersonalTask(updated);

                        LoadAndRefreshPersonalTasks();
                        string dueDisplay = updated.DueAtUtc.HasValue
                            ? updated.DueAtUtc.Value.ToLocalTime().ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture)
                            : "Chưa đặt";
                        Get<TextBlock>("SchedulerStatus").Text = String.Format(
                            "Đã dời hạn cá nhân \"{0}\" sang {1} (giữ nguyên lịch chạy: {2}).",
                            updated.Title,
                            dueDisplay,
                            updated.TriggerValue ?? "Thủ công");
                    }
                    catch (Exception e)
                    {
                        Get<TextBlock>("SchedulerStatus").Text = "Dời hạn thất bại (" + e.GetType().Name + "): " + e.Message;
                    }
                };
            }

            schedulerTimer = new DispatcherTimer();
            schedulerTimer.Interval = TimeSpan.FromSeconds(30);
            schedulerTimer.Tick += delegate { PollScheduledTasks(); };
            schedulerTimer.Start();
        }

        void LoadAndRefreshPersonalTasks()
        {
            if (sqliteV2Store != null)
            {
                try
                {
                    IReadOnlyList<PersonalTask> saved = sqliteV2Store.ListPersonalTasks();
                    personalTasks.Clear();
                    for (int i = 0; i < saved.Count; i++)
                    {
                        PersonalTask task = saved[i];
                        personalTasks.Add(task);
                        taskSchedulerService.Register(task);
                    }
                }
                catch (Exception)
                {
                }
            }
            RenderPersonalTasksList();
        }

        void RenderPersonalTasksList()
        {
            ListBox list = Get<ListBox>("PersonalTasksList");
            if (list == null) return;

            var lines = new List<string>();
            for (int i = 0; i < personalTasks.Count; i++)
            {
                PersonalTask task = personalTasks[i];
                string dueText = task.DueAtUtc.HasValue
                    ? task.DueAtUtc.Value.ToLocalTime().ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture)
                    : "Chưa đặt";
                string triggerText = task.TriggerKind == TriggerKind.Manual
                    ? "Thủ công"
                    : (task.TriggerValue ?? "");
                lines.Add(String.Format("{0} · Lịch chạy: {1} · Hạn cá nhân: {2}", task.Title, triggerText, dueText));
            }
            if (lines.Count == 0)
                lines.Add("Chưa có việc cá nhân nào trong SQLite v2.");
            list.ItemsSource = lines;
        }

        void PollScheduledTasks()
        {
            DateTime nowLocal = DateTime.Now;
            string hhmm = nowLocal.ToString("HH:mm", CultureInfo.InvariantCulture);
            string occurrence = nowLocal.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + " " + hhmm;

            for (int i = 0; i < personalTasks.Count; i++)
            {
                PersonalTask task = personalTasks[i];
                if (task.TriggerKind != TriggerKind.Time) continue;
                if (!String.Equals((task.TriggerValue ?? "").Trim(), hhmm, StringComparison.Ordinal)) continue;

                TaskDispatchResult dispatch = taskSchedulerService.TryTrigger(task.Id, occurrence);
                TextBlock statusBlock = Get<TextBlock>("SchedulerStatus");
                if (statusBlock == null) continue;

                if (dispatch.Status == TaskDispatchStatus.Dispatched)
                {
                    statusBlock.Text = String.Format(
                        "Lịch nền M11 đã kích hoạt \"{0}\" lúc {1} (Mã phiên: {2}).",
                        task.Title, hhmm, dispatch.RunId);
                }
                else if (dispatch.Status == TaskDispatchStatus.DeferredLocked)
                {
                    statusBlock.Text = String.Format(
                        "Lịch nền M11 tạm hoãn \"{0}\" lúc {1} vì máy đang khóa màn hình.",
                        task.Title, hhmm);
                }
            }
        }

        bool TryAcquireLease(string holderId)
        {
            if (activeLease != null) return false;
            activeLease = desktopLease.TryAcquire(holderId);
            return activeLease != null;
        }

        void ReleaseActiveLease()
        {
            DesktopLeaseToken lease = Interlocked.Exchange(ref activeLease, null);
            if (lease != null)
                lease.Dispose();
        }

        void Config(bool save)
        {
            FileDialog dialog = save ? (FileDialog)new SaveFileDialog() : new OpenFileDialog();
            dialog.Filter = "Cấu hình tìm kiếm|*.satw";
            if (dialog.ShowDialog(view) != true) return;
            try
            {
                var localPath = LocalFilePath.Validate(dialog.FileName, save);
                if (!String.Equals(Path.GetExtension(localPath), ".satw", StringComparison.OrdinalIgnoreCase) ||
                    files.Contains(localPath, StringComparer.OrdinalIgnoreCase))
                {
                    Status("Chọn tệp cấu hình .satw riêng, khác các tệp đầu vào.");
                    return;
                }
                var query = Get<TextBox>("Query");
                if (save) File.WriteAllText(localPath, "SATW1\n" + query.Text);
                else
                {
                    if (new FileInfo(localPath).Length > 2048) throw new InvalidDataException();
                    var s = File.ReadAllText(localPath);
                    if (!s.StartsWith("SATW1\n", StringComparison.Ordinal) || s.Length > 262) throw new InvalidDataException();
                    query.Text = s.Substring(6);
                }
                Status(save ? "Đã lưu điều kiện tìm kiếm." : "Đã mở điều kiện tìm kiếm. Danh sách tệp giữ nguyên.");
            }
            catch (Exception) { Status("Không thể đọc hoặc ghi cấu hình. Kiểm tra định dạng và quyền truy cập."); }
        }

        void Controls(bool running, bool paused, bool review = false)
        {
            busy = running;
            foreach (var name in new[] { "Choose", "Start", "Open", "Save" }) Btn(name).IsEnabled = !busy;
            Get<TextBox>("Query").IsEnabled = !busy;
            Btn("Pause").IsEnabled = busy && !paused && !review;
            Btn("Resume").IsEnabled = busy && paused;
            Btn("Stop").IsEnabled = busy;
        }

        public static RunRepository OpenStore(string dir)
        {
            dir = LocalFilePath.Validate(dir);
            var schema = Path.Combine(dir, "schema." + Guid.NewGuid().ToString("N") + ".sql");
            using (var src = typeof(Desktop).Assembly.GetManifestResourceStream("schema.sql"))
            using (var dst = new FileStream(schema, FileMode.CreateNew, FileAccess.Write)) src.CopyTo(dst);
            try { return new RunRepository(LocalFilePath.Validate(Path.Combine(dir, "progress.sqlite"), true), schema); }
            finally { File.Delete(schema); }
        }

        async Task Start()
        {
            if (files.Length == 0) { Status("Chọn ít nhất một tệp TXT."); return; }
            var dialog = new SaveFileDialog { Title = "Đặt tên thư mục kết quả mới", FileName = "KetQua-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"), AddExtension = false };
            if (dialog.ShowDialog(view) != true) return;
            try
            {
                output = LocalFilePath.Validate(dialog.FileName, true);
                if (Directory.Exists(output) || File.Exists(output)) { Status("Tên đã tồn tại. Chọn tên mới."); return; }
                id = Guid.NewGuid().ToString("N");
                if (!TryAcquireLease("batch-" + id))
                {
                    id = null;
                    Status("Tác vụ khác đang giữ quyền điều khiển máy tính. Hãy dừng tác vụ đó trước.");
                    return;
                }
                Directory.CreateDirectory(output);
                seq = -1;
                var adapter = new TextBatchAdapter(files, output, Get<TextBox>("Query").Text);
                coordinator = new ExecutionCoordinator(OpenStore(output), adapter, new TargetGuard(adapter));
                coordinator.SnapshotChanged += delegate(RunSnapshot s)
                {
                    view.Dispatcher.InvokeAsync(delegate { Update(s); });
                };
                Controls(true, false, true);
                Btn("Stop").IsEnabled = false;
                Status("Đang tạo phiên và kiểm tra đầu vào…");
                var spec = adapter.CreateSpec(id);
                await Task.Run(async delegate { await coordinator.StartAsync(spec, RunMode.Continuous, CancellationToken.None); });
            }
            catch (Exception e) { Fault(e); }
        }

        async Task ControlRun(string command)
        {
            try
            {
                if (command == "pause") await coordinator.PauseAsync(id);
                else if (command == "stop")
                {
                    inputAdapter.ReleaseAllHeldInputs();
                    if (coordinator != null && id != null)
                        await coordinator.EmergencyStopAsync(id);
                    ReleaseActiveLease();
                }
                else
                {
                    Controls(true, false, true);
                    Btn("Stop").IsEnabled = false;
                    await Task.Run(async delegate { await coordinator.ResumeAsync(id, CancellationToken.None); });
                }
            }
            catch (Exception e) { Fault(e); }
        }

        void Fault(Exception e)
        {
            id = null;
            ReleaseActiveLease();
            Controls(false, false);
            Status("Không hoàn tất (" + e.GetType().Name + "). Kiểm tra thư mục trước khi chạy lại: " + output);
        }

        void Update(RunSnapshot s)
        {
            if (s.RunId != id || s.Sequence <= seq) return;
            seq = s.Sequence;
            bool paused = s.State == RunState.Paused;
            bool review = s.State == RunState.Review;
            bool active = review || paused || s.State == RunState.Running || s.State == RunState.Ready;
            Controls(active, paused, review);
            if (!active) ReleaseActiveLease();
            if (s.State == RunState.Ready)
            {
                Btn("Pause").IsEnabled = false;
                Btn("Stop").IsEnabled = false;
            }
            var bar = Get<ProgressBar>("Progress");
            bar.Maximum = files.Length;
            bar.Value = s.Confirmed + s.Failed + s.Unknown;
            string[] states = { "Sẵn sàng", "Đang chạy", "Tạm dừng", "Cần đối chiếu", "Hoàn tất", "Lỗi", "Đã hủy", "Đã dừng" };
            Get<TextBlock>("Summary").Text = String.Format("{0}   •   Đã ghi {1}/{2}   •   Lỗi {3}   •   Chưa rõ {4}", states[(int)s.State], s.Confirmed, files.Length, s.Failed, s.Unknown);
            Status((s.Unknown > 0 ? "Đối chiếu trước khi chạy lại. " : "") + "Thư mục kết quả: " + output);
        }

        static class SqliteReadHelper
        {
            const int SQLITE_OK = 0;
            const int SQLITE_ROW = 100;
            const int SQLITE_OPEN_READONLY = 0x00000001;

            [DllImport("winsqlite3.dll", EntryPoint = "sqlite3_open_v2", CallingConvention = CallingConvention.Cdecl)]
            static extern int Open(byte[] filename, out IntPtr db, int flags, IntPtr vfs);

            [DllImport("winsqlite3.dll", EntryPoint = "sqlite3_close", CallingConvention = CallingConvention.Cdecl)]
            static extern int Close(IntPtr db);

            [DllImport("winsqlite3.dll", EntryPoint = "sqlite3_prepare_v2", CallingConvention = CallingConvention.Cdecl)]
            static extern int Prepare(IntPtr db, byte[] sql, int length, out IntPtr stmt, IntPtr tail);

            [DllImport("winsqlite3.dll", EntryPoint = "sqlite3_step", CallingConvention = CallingConvention.Cdecl)]
            static extern int Step(IntPtr stmt);

            [DllImport("winsqlite3.dll", EntryPoint = "sqlite3_finalize", CallingConvention = CallingConvention.Cdecl)]
            static extern int Finalize(IntPtr stmt);

            [DllImport("winsqlite3.dll", EntryPoint = "sqlite3_column_text", CallingConvention = CallingConvention.Cdecl)]
            static extern IntPtr ColumnText(IntPtr stmt, int index);

            [DllImport("winsqlite3.dll", EntryPoint = "sqlite3_column_bytes", CallingConvention = CallingConvention.Cdecl)]
            static extern int ColumnBytes(IntPtr stmt, int index);

            [DllImport("winsqlite3.dll", EntryPoint = "sqlite3_column_int", CallingConvention = CallingConvention.Cdecl)]
            static extern int ColumnInt(IntPtr stmt, int index);

            public static List<KnowledgeEntry> ListAllKnowledgeEntries(string dbPath)
            {
                var items = new List<KnowledgeEntry>();
                if (String.IsNullOrWhiteSpace(dbPath) || !File.Exists(dbPath)) return items;

                IntPtr db;
                if (Open(Utf8Z(dbPath), out db, SQLITE_OPEN_READONLY, IntPtr.Zero) != SQLITE_OK)
                    return items;

                try
                {
                    IntPtr stmt;
                    const string sql = "SELECT question_key, source_ref, revision, answer, verified FROM knowledge_entry ORDER BY question_key ASC, revision ASC, source_ref ASC";
                    if (Prepare(db, Utf8Z(sql), -1, out stmt, IntPtr.Zero) != SQLITE_OK)
                        return items;

                    try
                    {
                        while (Step(stmt) == SQLITE_ROW)
                        {
                            items.Add(new KnowledgeEntry
                            {
                                QuestionKey = ReadText(stmt, 0) ?? "",
                                SourceRef = ReadText(stmt, 1) ?? "",
                                Revision = ColumnInt(stmt, 2),
                                Answer = ReadText(stmt, 3) ?? "",
                                Verified = ColumnInt(stmt, 4) != 0
                            });
                        }
                    }
                    finally
                    {
                        Finalize(stmt);
                    }
                }
                finally
                {
                    Close(db);
                }

                return items;
            }

            public static string FindLatestUnfinishedRunId(string dbPath)
            {
                if (String.IsNullOrWhiteSpace(dbPath) || !File.Exists(dbPath)) return null;

                IntPtr db;
                if (Open(Utf8Z(dbPath), out db, SQLITE_OPEN_READONLY, IntPtr.Zero) != SQLITE_OK)
                    return null;

                try
                {
                    IntPtr stmt;
                    const string sql = "SELECT id FROM run WHERE state IN ('PAUSED','REVIEW','RUNNING','READY') ORDER BY started_at DESC LIMIT 1";
                    if (Prepare(db, Utf8Z(sql), -1, out stmt, IntPtr.Zero) != SQLITE_OK)
                        return null;

                    try
                    {
                        if (Step(stmt) == SQLITE_ROW)
                            return ReadText(stmt, 0);
                        return null;
                    }
                    finally
                    {
                        Finalize(stmt);
                    }
                }
                finally
                {
                    Close(db);
                }
            }

            static string ReadText(IntPtr stmt, int index)
            {
                IntPtr ptr = ColumnText(stmt, index);
                if (ptr == IntPtr.Zero) return null;
                int bytes = ColumnBytes(stmt, index);
                byte[] buf = new byte[bytes];
                if (bytes > 0) Marshal.Copy(ptr, buf, 0, bytes);
                return Encoding.UTF8.GetString(buf);
            }

            static byte[] Utf8Z(string text)
            {
                byte[] raw = Encoding.UTF8.GetBytes(text ?? "");
                byte[] z = new byte[raw.Length + 1];
                Buffer.BlockCopy(raw, 0, z, 0, raw.Length);
                return z;
            }
        }
    }
}
