using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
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
        readonly DesktopLease desktopLease = new DesktopLease();
        readonly WindowsInputAdapter inputAdapter = new WindowsInputAdapter();
        readonly WorkflowCatalog workflowCatalog;
        readonly WorkflowRecorder workflowRecorder = new WorkflowRecorder();
        readonly OnlinePolicy onlinePolicy = new OnlinePolicy();
        readonly ProfileStore profileStore;
        readonly KnowledgeStore knowledgeStore = new KnowledgeStore();
        readonly BackupService backupService = new BackupService();

        UserProfileConfig profileConfig;
        DesktopLeaseToken activeLease;
        string[] files = new string[0];
        string id, output;
        ExecutionCoordinator coordinator;
        bool busy;
        long seq = -1;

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
            Directory.CreateDirectory(dataDirectory);

            profileStore = new ProfileStore(dataDirectory);
            profileConfig = profileStore.Load();
            workflowCatalog = new WorkflowCatalog(Path.Combine(dataDirectory, "workflows"));
            LoadPersistedKnowledge();

            using (var stream = typeof(Desktop).Assembly.GetManifestResourceStream("WorkflowsView.xaml"))
                view = (Window)XamlReader.Load(stream);

            BindBatchTab();
            BindWorkflowAndRecordTab();
            BindOnlinePolicyTab();
            BindKnowledgeTab();
            BindBackupTab();

            view.Closing += delegate(object sender, System.ComponentModel.CancelEventArgs e)
            {
                e.Cancel = busy;
                if (busy) Status("Hãy dừng lượt chạy trước khi đóng.");
            };
            view.Closed += delegate
            {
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
                        Btn("RecordToggle").Content = "Dừng ghi & Lưu";
                        Get<TextBlock>("RecordStatus").Text = "Đang ghi cửa sổ đích: " + target + " (không lưu mật khẩu/trường nhạy cảm).";
                    }
                    else
                    {
                        string target = workflowRecorder.TargetWindowTitle;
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
                    ReleaseActiveLease();
                    Get<TextBlock>("RecordStatus").Text = "Lỗi ghi/lưu quy trình (" + e.GetType().Name + "): " + e.Message;
                }
            };
        }

        void RefreshCatalogList()
        {
            try
            {
                IReadOnlyList<WorkflowMetadata> workflows = workflowCatalog.ListAll();
                var display = new List<string>();
                for (int i = 0; i < workflows.Count; i++)
                {
                    WorkflowMetadata wf = workflows[i];
                    int stepCount = wf.Steps != null ? wf.Steps.Count : 0;
                    display.Add(String.Format("{0} ({1} bước)", wf.Name, stepCount));
                }
                Get<ListBox>("CatalogList").ItemsSource = display;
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
                }
                catch (Exception e)
                {
                    Get<TextBlock>("OnlineStatus").Text = "Không thể chuyển chế độ Online (" + e.GetType().Name + ").";
                }
            };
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

        void LoadPersistedKnowledge()
        {
            string knowledgePath = Path.Combine(dataDirectory, "knowledge.txt");
            if (!File.Exists(knowledgePath)) return;
            try
            {
                knowledgeStore.ImportFromFile(knowledgePath);
            }
            catch (Exception)
            {
            }
        }

        void BindKnowledgeTab()
        {
            Btn("KnowledgeSearch").Click += delegate
            {
                string query = Get<TextBox>("KnowledgeQuery").Text;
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
            };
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
        }

        bool TryAcquireLease(string holderId)
        {
            if (activeLease != null) return false;
            activeLease = desktopLease.TryAcquire(holderId);
            return activeLease != null;
        }

        void ReleaseActiveLease()
        {
            if (activeLease != null)
            {
                activeLease.Dispose();
                activeLease = null;
            }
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
    }
}
