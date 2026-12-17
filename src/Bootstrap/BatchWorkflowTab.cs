using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using Automation.Application;
using Automation.Domain;
using Automation.Infrastructure;

namespace Automation.Bootstrap
{
    public sealed partial class Desktop
    {
        BatchSessionStore batchSessionStore;
        BatchSessionState activeBatchSession;
        List<WorkflowMetadata> batchWorkflows = new List<WorkflowMetadata>();
        List<Dictionary<string, string>> batchLoadedRows = new List<Dictionary<string, string>>();
        List<string> batchColumns = new List<string>();
        readonly Dictionary<int, ComboBox> batchMappingBoxes = new Dictionary<int, ComboBox>();
        bool batchRunning;
        bool batchPauseRequested;
        bool batchStopRequested;

        void BindBatchWorkflowTab()
        {
            batchSessionStore = new BatchSessionStore(dataDirectory);

            Button refreshBtn = Btn("BatchRefreshBtn");
            if (refreshBtn != null) refreshBtn.Click += delegate { RefreshBatchWorkflowList(); };

            ComboBox wfBox = Get<ComboBox>("BatchWorkflowBox");
            if (wfBox != null) wfBox.SelectionChanged += delegate { RebuildBatchMappingPanel(); };

            Button chooseDataBtn = Btn("BatchChooseDataBtn");
            if (chooseDataBtn != null) chooseDataBtn.Click += delegate { ChooseBatchDataFile(); };

            Button startBtn = Btn("BatchStartBtn");
            if (startBtn != null) startBtn.Click += async delegate { await StartNewBatchWorkflowAsync(); };

            Button pauseBtn = Btn("BatchPauseBtn");
            if (pauseBtn != null) pauseBtn.Click += delegate
            {
                if (!batchRunning) return;
                batchPauseRequested = true;
                SetBatchStatus("Đang chờ hoàn tất dòng hiện tại rồi tạm dừng…");
            };

            Button stopBtn = Btn("BatchStopBtn");
            if (stopBtn != null) stopBtn.Click += delegate
            {
                if (!batchRunning) return;
                batchStopRequested = true;
                if (replayStop != null) replayStop.Cancel();
                inputAdapter.ReleaseAllHeldInputs();
                SetBatchStatus("Đã gửi lệnh dừng khẩn cấp…");
            };

            Button markOkBtn = Btn("BatchMarkConfirmedBtn");
            if (markOkBtn != null) markOkBtn.Click += delegate { ReconcileSelectedUnknown(true); };

            Button markRetryBtn = Btn("BatchMarkRetryBtn");
            if (markRetryBtn != null) markRetryBtn.Click += delegate { ReconcileSelectedUnknown(false); };

            Button resumeSavedBtn = Btn("BatchResumeSavedBtn");
            if (resumeSavedBtn != null) resumeSavedBtn.Click += async delegate { await ResumeBatchWorkflowAsync(); };

            Button dismissBtn = Btn("BatchDismissRecoveryBtn");
            if (dismissBtn != null) dismissBtn.Click += delegate
            {
                if (batchRunning) return;
                batchSessionStore.Clear();
                activeBatchSession = null;
                HideBatchRecoveryBanner();
                RefreshBatchRowsList();
                SetBatchStatus("Đã bỏ qua phiên cũ. Sẵn sàng tạo lượt chạy mới.");
            };

            Button openTxtOut = Btn("OpenTxtOutputBtn");
            if (openTxtOut != null) openTxtOut.Click += delegate
            {
                if (!String.IsNullOrWhiteSpace(output) && Directory.Exists(output))
                    Process.Start("explorer.exe", "\"" + output + "\"");
            };

            RefreshBatchWorkflowList();
            CheckBatchSessionRecovery();
        }

        void RefreshBatchWorkflowList()
        {
            ComboBox wfBox = Get<ComboBox>("BatchWorkflowBox");
            if (wfBox == null) return;
            batchWorkflows = workflowCatalog.ListAll().OrderByDescending(w => w.UpdatedUtc).ToList();
            wfBox.Items.Clear();
            foreach (WorkflowMetadata wf in batchWorkflows)
                wfBox.Items.Add(wf.Name + " (" + wf.Steps.Count + " bước)");
            if (wfBox.Items.Count > 0 && wfBox.SelectedIndex < 0)
                wfBox.SelectedIndex = 0;
            RebuildBatchMappingPanel();
        }

        WorkflowMetadata SelectedBatchWorkflow()
        {
            ComboBox wfBox = Get<ComboBox>("BatchWorkflowBox");
            if (wfBox == null || wfBox.SelectedIndex < 0 || wfBox.SelectedIndex >= batchWorkflows.Count)
                return null;
            return batchWorkflows[wfBox.SelectedIndex];
        }

        void ChooseBatchDataFile()
        {
            var dialog = new OpenFileDialog
            {
                Title = "Chọn tệp dữ liệu Excel, CSV hoặc JSON",
                Filter = "Bảng dữ liệu (*.xlsx;*.csv;*.json)|*.xlsx;*.csv;*.json|Tất cả|*.*"
            };
            if (dialog.ShowDialog(view) != true) return;
            LoadBatchDataFile(dialog.FileName);
        }

        bool LoadBatchDataFile(string path)
        {
            try
            {
                string full = LocalFilePath.Validate(path, false);
                var adapter = new TabularDataAdapter();
                string ext = Path.GetExtension(full).ToLowerInvariant();
                IReadOnlyList<Dictionary<string, string>> rows;
                if (ext == ".xlsx") rows = adapter.ReadXlsx(full);
                else if (ext == ".csv") rows = adapter.ReadCsv(full);
                else if (ext == ".json") rows = adapter.ReadJson(full);
                else throw new InvalidOperationException("Chỉ hỗ trợ định dạng .xlsx, .csv hoặc .json.");

                batchLoadedRows = new List<Dictionary<string, string>>(rows);
                var colSet = new List<string>();
                foreach (Dictionary<string, string> r in batchLoadedRows)
                {
                    foreach (string k in r.Keys)
                        if (!colSet.Contains(k, StringComparer.OrdinalIgnoreCase)) colSet.Add(k);
                }
                batchColumns = colSet;
                TextBlock lbl = Get<TextBlock>("BatchDataLabel");
                if (lbl != null)
                {
                    lbl.Text = String.Format("{0} ({1} dòng · {2} cột)", Path.GetFileName(full), batchLoadedRows.Count, batchColumns.Count);
                    lbl.Tag = full;
                }
                RebuildBatchMappingPanel();
                SetBatchStatus("Đã nạp " + batchLoadedRows.Count + " dòng dữ liệu. Kiểm tra ghép cột rồi bấm Bắt đầu chạy lô.");
                return true;
            }
            catch (Exception ex)
            {
                SetBatchStatus("Không đọc được tệp dữ liệu: " + ex.Message);
                return false;
            }
        }

        void RebuildBatchMappingPanel()
        {
            StackPanel panel = Get<StackPanel>("BatchMappingPanel");
            if (panel == null) return;
            panel.Children.Clear();
            batchMappingBoxes.Clear();

            WorkflowMetadata wf = SelectedBatchWorkflow();
            if (wf == null || wf.Steps == null)
            {
                panel.Children.Add(new TextBlock { Text = "Chọn quy trình để cấu hình ghép cột.", Foreground = System.Windows.Media.Brushes.Gray, FontSize = 12 });
                return;
            }

            int shown = 0;
            for (int i = 0; i < wf.Steps.Count; i++)
            {
                Step s = wf.Steps[i];
                if (!BatchWorkflowPlanner.IsTextBindableStep(s)) continue;
                shown++;
                var rowPanel = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
                var cb = new ComboBox { Width = 220, Padding = new Thickness(4, 2, 4, 2) };
                DockPanel.SetDock(cb, Dock.Right);
                cb.Items.Add("(Giữ nguyên / dùng {{Cột}})");
                foreach (string col in batchColumns) cb.Items.Add(col);
                cb.SelectedIndex = 0;

                if (activeBatchSession != null && activeBatchSession.WorkflowId == wf.Id
                    && activeBatchSession.StepColumnMap != null)
                {
                    string savedCol;
                    if (activeBatchSession.StepColumnMap.TryGetValue(i.ToString(), out savedCol))
                    {
                        for (int c = 1; c < cb.Items.Count; c++)
                            if (String.Equals(cb.Items[c].ToString(), savedCol, StringComparison.OrdinalIgnoreCase)) { cb.SelectedIndex = c; break; }
                    }
                }

                string sample = (s.ValueTemplate ?? "").Trim();
                if (sample.Length > 34) sample = sample.Substring(0, 31) + "…";
                rowPanel.Children.Add(cb);
                rowPanel.Children.Add(new TextBlock { Text = "Bước " + (i + 1) + ": " + sample, VerticalAlignment = VerticalAlignment.Center, FontSize = 12.5 });
                panel.Children.Add(rowPanel);
                batchMappingBoxes[i] = cb;
            }

            if (shown == 0)
            {
                panel.Children.Add(new TextBlock { Text = "Quy trình chưa có bước gõ chữ (Text) hoặc {{Cột}}. Bạn vẫn có thể chạy lặp theo số dòng.", Foreground = System.Windows.Media.Brushes.Gray, FontSize = 12 });
            }
        }

        Dictionary<int, string> ReadStepColumnMap()
        {
            var map = new Dictionary<int, string>();
            foreach (KeyValuePair<int, ComboBox> kv in batchMappingBoxes)
            {
                if (kv.Value.SelectedIndex > 0)
                    map[kv.Key] = kv.Value.SelectedItem.ToString();
            }
            return map;
        }

        async Task StartNewBatchWorkflowAsync()
        {
            if (batchRunning) return;
            WorkflowMetadata wf = SelectedBatchWorkflow();
            TextBlock lbl = Get<TextBlock>("BatchDataLabel");
            string dataPath = lbl != null ? lbl.Tag as string : null;
            if (wf == null) { SetBatchStatus("Hãy chọn một quy trình trước khi chạy."); return; }
            if (String.IsNullOrWhiteSpace(dataPath) || batchLoadedRows.Count == 0) { SetBatchStatus("Hãy chọn tệp Excel/CSV/JSON có ít nhất 1 dòng."); return; }

            var map = ReadStepColumnMap();
            var strMap = new Dictionary<string, string>();
            foreach (KeyValuePair<int, string> kv in map) strMap[kv.Key.ToString()] = kv.Value;

            activeBatchSession = new BatchSessionState
            {
                SessionId = Guid.NewGuid().ToString("N"),
                WorkflowId = wf.Id,
                WorkflowName = wf.Name,
                DataFilePath = dataPath,
                Status = BatchSessionStatus.Ready,
                StepColumnMap = strMap
            };
            for (int i = 0; i < batchLoadedRows.Count; i++)
            {
                activeBatchSession.Rows.Add(new BatchRowRecord
                {
                    Index = i,
                    Preview = BatchWorkflowPlanner.FormatRowPreview(i, batchLoadedRows[i]),
                    Status = BatchRowStatus.Pending
                });
            }
            batchSessionStore.Save(activeBatchSession);
            HideBatchRecoveryBanner();
            await ExecuteBatchSessionAsync(wf, map);
        }

        async Task ResumeBatchWorkflowAsync()
        {
            if (batchRunning || activeBatchSession == null) return;
            if (activeBatchSession.Rows.Any(r => r.Status == BatchRowStatus.Unknown))
            {
                SetBatchStatus("Còn dòng ở trạng thái Chưa rõ. Hãy chọn dòng đó và bấm Đã nhập rồi hoặc Chưa nhập trước.");
                return;
            }
            WorkflowMetadata wf = workflowCatalog.Load(activeBatchSession.WorkflowId);
            if (wf == null) { SetBatchStatus("Không tìm thấy quy trình gốc của phiên cũ (" + activeBatchSession.WorkflowName + ")."); return; }
            if (!LoadBatchDataFile(activeBatchSession.DataFilePath)) return;

            var map = new Dictionary<int, string>();
            if (activeBatchSession.StepColumnMap != null)
            {
                foreach (KeyValuePair<string, string> kv in activeBatchSession.StepColumnMap)
                {
                    int idx;
                    if (Int32.TryParse(kv.Key, out idx)) map[idx] = kv.Value;
                }
            }
            HideBatchRecoveryBanner();
            await ExecuteBatchSessionAsync(wf, map);
        }

        async Task ExecuteBatchSessionAsync(WorkflowMetadata wf, Dictionary<int, string> map)
        {
            batchRunning = true;
            batchPauseRequested = false;
            batchStopRequested = false;
            SetBatchButtons(true);
            activeBatchSession.Status = BatchSessionStatus.Running;
            batchSessionStore.Save(activeBatchSession);
            RefreshBatchRowsList();

            try
            {
                for (int i = 0; i < activeBatchSession.Rows.Count; i++)
                {
                    BatchRowRecord rec = activeBatchSession.Rows[i];
                    if (rec.Status != BatchRowStatus.Pending) continue;
                    if (batchPauseRequested)
                    {
                        activeBatchSession.Status = BatchSessionStatus.Paused;
                        batchSessionStore.Save(activeBatchSession);
                        ShowBatchRecoveryBanner();
                        SetBatchStatus("Đã tạm dừng trước dòng " + (i + 1) + ". Bấm Chạy tiếp phần còn lại khi sẵn sàng.");
                        return;
                    }
                    if (batchStopRequested) break;
                    if (i >= batchLoadedRows.Count)
                    {
                        rec.Status = BatchRowStatus.Failed;
                        rec.Message = "Tệp dữ liệu hiện tại ít dòng hơn lúc bắt đầu phiên.";
                        batchSessionStore.Save(activeBatchSession);
                        break;
                    }

                    rec.Status = BatchRowStatus.InFlight;
                    rec.Message = "Đang chạy…";
                    batchSessionStore.Save(activeBatchSession);
                    RefreshBatchRowsList(i);
                    SetBatchStatus(String.Format("Đang chạy dòng {0}/{1} · {2} · Ctrl+Shift+F11 dừng khẩn", i + 1, activeBatchSession.Rows.Count, rec.Preview));

                    WorkflowMetadata bound = BatchWorkflowPlanner.BindWorkflowForRow(wf, batchLoadedRows[i], map);
                    string err = await PlayMacroOnceAsync(bound, 0);
                    if (err == null)
                    {
                        rec.Status = BatchRowStatus.Confirmed;
                        rec.Message = "Đã xong";
                        batchSessionStore.Save(activeBatchSession);
                        RefreshBatchRowsList(i);
                    }
                    else
                    {
                        rec.Status = BatchRowStatus.Unknown;
                        rec.Message = err;
                        activeBatchSession.Status = BatchSessionStatus.Review;
                        batchSessionStore.Save(activeBatchSession);
                        RefreshBatchRowsList(i);
                        ShowBatchRecoveryBanner();
                        SetBatchStatus("Dừng tại dòng " + (i + 1) + " để đối chiếu. Kiểm tra ứng dụng đích rồi chọn Đã nhập rồi hoặc Chưa nhập.");
                        return;
                    }
                }

                if (batchStopRequested)
                {
                    activeBatchSession.Status = BatchSessionStatus.Stopped;
                    batchSessionStore.Save(activeBatchSession);
                    ShowBatchRecoveryBanner();
                    SetBatchStatus("Đã dừng khẩn cấp. Tiến độ đã được lưu an toàn.");
                }
                else
                {
                    activeBatchSession.Status = BatchSessionStatus.Completed;
                    batchSessionStore.Save(activeBatchSession);
                    batchSessionStore.Clear();
                    RefreshBatchRowsList();
                    SetBatchStatus("Hoàn tất toàn bộ " + activeBatchSession.Rows.Count + " dòng dữ liệu.");
                }
            }
            finally
            {
                batchRunning = false;
                SetBatchButtons(false);
            }
        }

        void CheckBatchSessionRecovery()
        {
            if (batchSessionStore == null) return;
            try
            {
                BatchSessionState saved = batchSessionStore.LoadForRecovery();
                if (saved == null || saved.Status == BatchSessionStatus.Completed) return;
                activeBatchSession = saved;
                if (File.Exists(saved.DataFilePath)) LoadBatchDataFile(saved.DataFilePath);
                RefreshBatchRowsList();
                ShowBatchRecoveryBanner();
            }
            catch (Exception) { }
        }

        void ReconcileSelectedUnknown(bool alreadyEntered)
        {
            if (activeBatchSession == null || batchRunning) return;
            ListBox list = Get<ListBox>("BatchRowsList");
            int idx = list != null ? list.SelectedIndex : -1;
            if (idx < 0 || idx >= activeBatchSession.Rows.Count || activeBatchSession.Rows[idx].Status != BatchRowStatus.Unknown)
                idx = activeBatchSession.Rows.FindIndex(r => r.Status == BatchRowStatus.Unknown);
            if (idx < 0) return;

            BatchWorkflowPlanner.ReconcileUnknownRow(activeBatchSession, idx, alreadyEntered);
            batchSessionStore.Save(activeBatchSession);
            RefreshBatchRowsList(idx);
            ShowBatchRecoveryBanner();
            SetBatchStatus(alreadyEntered
                ? "Đã đánh dấu dòng " + (idx + 1) + " là Đã nhập rồi."
                : "Đã đưa dòng " + (idx + 1) + " về Chờ để chạy lại.");
        }

        void ShowBatchRecoveryBanner()
        {
            Border banner = Get<Border>("BatchRecoveryBanner");
            TextBlock txt = Get<TextBlock>("BatchRecoveryText");
            if (banner == null || txt == null || activeBatchSession == null) return;
            int done = activeBatchSession.Rows.Count(r => r.Status == BatchRowStatus.Confirmed);
            int unk = activeBatchSession.Rows.Count(r => r.Status == BatchRowStatus.Unknown);
            int pend = activeBatchSession.Rows.Count(r => r.Status == BatchRowStatus.Pending);
            int fail = activeBatchSession.Rows.Count(r => r.Status == BatchRowStatus.Failed);
            txt.Text = String.Format("Phiên đang dở: \"{0}\" · Đã xong: {1} · Chưa rõ: {2} · Chờ: {3} · Lỗi: {4}.",
                activeBatchSession.WorkflowName, done, unk, pend, fail);
            banner.Visibility = Visibility.Visible;
            Btn("BatchMarkConfirmedBtn").IsEnabled = Btn("BatchMarkRetryBtn").IsEnabled = unk > 0;
            Btn("BatchResumeSavedBtn").IsEnabled = unk == 0 && pend > 0;
        }

        void HideBatchRecoveryBanner()
        {
            Border banner = Get<Border>("BatchRecoveryBanner");
            if (banner != null) banner.Visibility = Visibility.Collapsed;
        }

        void RefreshBatchRowsList(int selectIndex = -1)
        {
            ListBox list = Get<ListBox>("BatchRowsList");
            ProgressBar bar = Get<ProgressBar>("BatchProgress");
            if (list == null) return;
            list.Items.Clear();
            if (activeBatchSession == null)
            {
                if (bar != null) bar.Value = 0;
                return;
            }
            int done = 0;
            foreach (BatchRowRecord r in activeBatchSession.Rows)
            {
                if (r.Status == BatchRowStatus.Confirmed) done++;
                string tag = r.Status == BatchRowStatus.Confirmed ? "[Đã xong]" :
                    r.Status == BatchRowStatus.InFlight ? "[Đang chạy]" :
                    r.Status == BatchRowStatus.Unknown ? "[CHƯA RÕ · CẦN ĐỐI CHIẾU]" :
                    r.Status == BatchRowStatus.Failed ? "[Lỗi]" : "[Chờ]";
                string line = tag + " " + r.Preview + (String.IsNullOrWhiteSpace(r.Message) ? "" : " — " + r.Message);
                list.Items.Add(line);
            }
            if (bar != null)
                bar.Value = activeBatchSession.Rows.Count > 0 ? (done * 100.0 / activeBatchSession.Rows.Count) : 0;
            if (selectIndex >= 0 && selectIndex < list.Items.Count)
            {
                list.SelectedIndex = selectIndex;
                list.ScrollIntoView(list.Items[selectIndex]);
            }
        }

        void SetBatchButtons(bool running)
        {
            Btn("BatchStartBtn").IsEnabled = !running;
            Btn("BatchChooseDataBtn").IsEnabled = !running;
            Btn("BatchRefreshBtn").IsEnabled = !running;
            Btn("BatchPauseBtn").IsEnabled = running;
            Btn("BatchStopBtn").IsEnabled = running;
            ComboBox wfBox = Get<ComboBox>("BatchWorkflowBox");
            if (wfBox != null) wfBox.IsEnabled = !running;
        }

        void SetBatchStatus(string text)
        {
            TextBlock st = Get<TextBlock>("BatchStatus");
            if (st != null) st.Text = text;
        }
    }
}
