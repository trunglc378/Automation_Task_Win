using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using Automation.Application;
using Automation.Domain;
using Automation.Infrastructure;

static class P1Checks
{
    public static void Run(string dir, Action<bool, string> check)
    {
        // P0-03: SQLite v1 -> v2 upgrade on a copy
        string v1Copy = Path.Combine(dir, "satw-v1-copy.db");
        string schemaV1 = Path.GetFullPath(Path.Combine(".docs", "Bao cao 4", "database", "schema.sql"));
        string upgradeV2 = Path.GetFullPath(Path.Combine(".docs", "Bao cao 4", "database", "upgrade-v2.sql"));
        var repo = new RunRepository(v1Copy, schemaV1);
        check(SqliteSchemaMigrator.GetUserVersion(v1Copy) == "1", "P0 SQLite v1 baseline created");
        string bak = SqliteSchemaMigrator.UpgradeV1ToV2(v1Copy, upgradeV2);
        check(File.Exists(bak) && SqliteSchemaMigrator.GetUserVersion(v1Copy) == "2", "P0 SQLite upgrade-v2.sql on copy");

        // P1/P2 Infrastructure: RunRepository reopens v2 DB + SqliteV2Store persistence & integrity
        var repoV2 = new RunRepository(v1Copy, schemaV1);
        var v2Spec = new RunSpec
        {
            RunId = "run-v2-1",
            PathRef = "wf-v2.json",
            VersionHash = "hash-v2",
            Records = new List<RecordInput> { new RecordInput { RecordId = "rec-v2-1", RecordKey = "HS-001" } }
        };
        var v2Snap = new RunSnapshot { RunId = "run-v2-1", State = RunState.Running, Sequence = 1 };
        repoV2.InitializeRunAsync(v2Spec, v2Snap, CancellationToken.None).GetAwaiter().GetResult();
        RunSnapshot recoveredV2 = repoV2.LoadRecoveryAsync("run-v2-1", CancellationToken.None).GetAwaiter().GetResult();
        check(recoveredV2 != null && recoveredV2.RunId == "run-v2-1", "P1 RunRepository reopens and operates on SQLite v2");

        var v2Store = new SqliteV2Store(v1Copy);
        check(v2Store.CheckIntegrity(), "P1 SqliteV2Store CheckIntegrity ok");
        v2Store.SaveKnowledgeEntry(new KnowledgeEntry
        {
            QuestionKey = "quy-dinh-luu-tru",
            SourceRef = "ND30-2020.pdf#p12",
            Revision = 1,
            Answer = "Lưu trữ hồ sơ tối thiểu 05 năm.",
            Verified = true
        });
        var kbEntries = v2Store.GetKnowledgeEntries("quy-dinh-luu-tru");
        check(kbEntries.Count == 1 && kbEntries[0].Verified && kbEntries[0].Answer == "Lưu trữ hồ sơ tối thiểu 05 năm.",
            "P1 SqliteV2Store knowledge_entry save and read");

        v2Store.SavePersonalTask(new PersonalTask
        {
            Id = "task-v2-1",
            Title = "Tổng hợp báo cáo tuần",
            DueAtUtc = new DateTime(2026, 6, 1, 8, 0, 0, DateTimeKind.Utc),
            TriggerKind = TriggerKind.Time,
            TriggerValue = "08:00",
            NeedsUi = false
        });
        var savedTasks = v2Store.ListPersonalTasks();
        check(savedTasks.Count == 1 && savedTasks[0].Id == "task-v2-1" && savedTasks[0].Title == "Tổng hợp báo cáo tuần",
            "P1 SqliteV2Store personal_task save and list");

        bool firstRunRecorded = v2Store.RecordTaskRun("task-v2-1", "2026-06-01", "run-v2-1");
        bool dupRunRecorded = v2Store.RecordTaskRun("task-v2-1", "2026-06-01", "run-v2-1");
        check(firstRunRecorded && !dupRunRecorded, "P1 SqliteV2Store task_run blocks duplicate occurrence");

        var reportDraft = new ReportDraft
        {
            Id = "draft-v2-1",
            PeriodKey = "2026-06",
            Unit = "Phòng Hành chính",
            TemplateVersion = "v1"
        };
        reportDraft.Sources.Add(new ReportMetricRow { Metric = "so_ho_so", SourceKey = "src-1", RecordId = "rec-v2-1", Value = 1m });
        v2Store.SaveReportDraft(reportDraft);
        check(v2Store.CheckIntegrity(), "P1 SqliteV2Store report_draft save preserves integrity");

        // P1-01: DesktopLease (M03, FR-32)
        var lease = new DesktopLease();
        using (DesktopLeaseToken t1 = lease.TryAcquire("run-1"))
        {
            check(t1 != null && lease.IsHeld && lease.CurrentHolder == "run-1", "P1 DesktopLease exclusive acquire");
            check(lease.TryAcquire("run-2") == null, "P1 DesktopLease blocks second holder");
        }
        check(!lease.IsHeld && lease.TryAcquire("run-2") != null, "P1 DesktopLease releases cleanly");

        // P1-01: WorkflowCatalog, Queue, PackageService (M02, FR-01, FR-17, FR-18)
        var catalog = new WorkflowCatalog(Path.Combine(dir, "catalog"));
        var wf = new WorkflowMetadata
        {
            Name = "Nhập hồ sơ mẫu",
            Description = "Quy trình thử P1",
            Steps = new List<Step>
            {
                new Step { Key = "nhap-ten", ValueTemplate = "{{HoTen}}", HasExternalEffect = false, Target = new TargetSpec { Application = "Notepad", Selector = "Edit" } }
            }
        };
        WorkflowMetadata saved = catalog.Save(wf);
        WorkflowMetadata loaded = catalog.Load(saved.Id);
        check(loaded != null && loaded.Name == "Nhập hồ sơ mẫu" && loaded.Steps.Count == 1, "P1 WorkflowCatalog save and load");
        WorkflowMetadata dup = catalog.Duplicate(saved.Id, "Bản sao");
        check(dup.Id != saved.Id && catalog.ListAll().Count == 2, "P1 WorkflowCatalog duplicate");

        var queue = new WorkflowQueue();
        QueueItem q1 = queue.Enqueue(saved.Id, "run-q1");
        QueueItem next = queue.DequeueNext();
        queue.Complete(next.QueueId, QueueItemState.Completed, "OK");
        check(next.QueueId == q1.QueueId && queue.DequeueNext() == null, "P1 WorkflowQueue FIFO");

        var pkgSvc = new WorkflowPackageService();
        string pkgPath = Path.Combine(dir, "export.satwpkg");
        pkgSvc.ExportPackage(saved, pkgPath);
        WorkflowMetadata imported = pkgSvc.ImportPackage(pkgPath);
        check(imported.Name == saved.Name && imported.VersionHash == saved.VersionHash, "P1 WorkflowPackageService export/import");
        File.AppendAllText(pkgPath, "TAMPERED");
        bool tamperRejected = false;
        try { pkgSvc.ImportPackage(pkgPath); }
        catch (InvalidDataException) { tamperRejected = true; }
        check(tamperRejected, "P1 WorkflowPackageService rejects tampered package");

        // P1-03: WorkflowRecorder sensitive field filter (M01, FR-02, FR-03)
        var recorder = new WorkflowRecorder();
        recorder.Start("UngDungMau");
        bool okNormal = recorder.TryCapture(RecordedActionKind.TypeText, "UngDungMau", "txtHoTen", "Nguyễn Văn A", false);
        bool okPass = recorder.TryCapture(RecordedActionKind.TypeText, "UngDungMau", "txtPassword", "Secret123!", false);
        bool okOtherWin = recorder.TryCapture(RecordedActionKind.TypeText, "CuaSoKhac", "txtHoTen", "Ignored", false);
        recorder.Stop();
        WorkflowDefinition def = recorder.ToWorkflowDefinition("UngDungMau");
        check(okNormal && !okPass && !okOtherWin && def.Steps.Count == 1 && def.Steps[0].ValueTemplate == "Nguyễn Văn A",
            "P1 WorkflowRecorder captures target window and blocks passwords");

        // SCR-02 fixes: word-boundary sensitive keyword & smart title normalization
        check(!WindowsGlobalInputHook.IsSensitiveContext(IntPtr.Zero, "Shopping Cart - Google Chrome")
            && !WindowsGlobalInputHook.IsSensitiveContext(IntPtr.Zero, "Snipping Tool")
            && WindowsGlobalInputHook.IsSensitiveContext(IntPtr.Zero, "Enter PIN Code")
            && WindowsGlobalInputHook.IsSensitiveContext(IntPtr.Zero, "Xác thực OTP"),
            "SCR-02 sensitive keyword uses word boundary for short tokens");
        check(MacroWindow.NormalizeTitle("*Untitled - Notepad") == "Untitled - Notepad"
            && MacroWindow.NormalizeTitle("(3) Inbox - Gmail - Google Chrome") == "Inbox - Gmail - Google Chrome"
            && MacroWindow.NormalizeTitle("BaoCao.docx - Saved") == "BaoCao.docx"
            && MacroWindow.NormalizeTitle("BaoCao.docx - Đã lưu") == "BaoCao.docx",
            "SCR-02 MacroWindow.NormalizeTitle strips unsaved marker, badge count and saved suffix");

        // SCR-01/04/05 batch workflow planner & durable crash recovery store
        var tplWf = new WorkflowMetadata
        {
            Id = "wf-batch",
            Name = "Nhập cán bộ",
            Steps = new List<Step>
            {
                new Step { Key = "s1", ValueTemplate = "Mau", Target = new TargetSpec { Application = "Notepad", Selector = "SATW2:0:x:Text" } },
                new Step { Key = "s2", ValueTemplate = "Xin chào {{HoTen}} - {{Phong}}", Target = new TargetSpec { Application = "Notepad", Selector = "SATW2:0:x:Text" } }
            }
        };
        var rowData = new Dictionary<string, string> { { "MaSo", "001" }, { "HoTen", "Nguyễn Văn A" }, { "Phong", "Tổ chức" } };
        var boundWf = BatchWorkflowPlanner.BindWorkflowForRow(tplWf, rowData, new Dictionary<int, string> { { 0, "MaSo" } });
        check(boundWf.Steps[0].ValueTemplate == "001" && boundWf.Steps[1].ValueTemplate == "Xin chào Nguyễn Văn A - Tổ chức",
            "SCR-01/04/05 BatchWorkflowPlanner binds explicit column map and {{placeholder}}");

        var bsStore = new BatchSessionStore(Path.Combine(dir, "batch-store"));
        var sess = new BatchSessionState { SessionId = "s1", WorkflowId = "wf-batch", WorkflowName = "Nhập cán bộ", DataFilePath = "d.csv", Status = BatchSessionStatus.Running };
        sess.Rows.Add(new BatchRowRecord { Index = 0, Preview = "Dòng 1", Status = BatchRowStatus.Confirmed });
        sess.Rows.Add(new BatchRowRecord { Index = 1, Preview = "Dòng 2", Status = BatchRowStatus.InFlight });
        sess.Rows.Add(new BatchRowRecord { Index = 2, Preview = "Dòng 3", Status = BatchRowStatus.Pending });
        bsStore.Save(sess);
        var recovered = bsStore.LoadForRecovery();
        check(recovered != null && recovered.Status == BatchSessionStatus.Review && recovered.Rows[1].Status == BatchRowStatus.Unknown,
            "SCR-05 BatchSessionStore transitions InFlight to Unknown on reload");
        BatchWorkflowPlanner.ReconcileUnknownRow(recovered, 1, false);
        check(recovered.Rows[1].Status == BatchRowStatus.Pending && recovered.Status == BatchSessionStatus.Paused,
            "SCR-05 BatchWorkflowPlanner reconciles Unknown row back to Pending/Paused");

        // P1-04: TabularDataAdapter CSV UTF-8 (M05, FR-08)
        var tabular = new TabularDataAdapter();
        string csvPath = Path.Combine(dir, "sample.csv");
        tabular.WriteCsv(csvPath, new[] { "MaHoSo", "HoTen" }, new[]
        {
            (IReadOnlyDictionary<string, string>)new Dictionary<string, string> { { "MaHoSo", "HS-01" }, { "HoTen", "Trần Thị Bình, Phòng A" } }
        });
        var rows = tabular.ReadCsv(csvPath);
        check(rows.Count == 1 && rows[0]["HoTen"] == "Trần Thị Bình, Phòng A", "P1 TabularDataAdapter CSV Vietnamese roundtrip");

        // P1-04: TabularDataAdapter JSON & XLSX Vietnamese + leading zero "001" (M05, FR-08)
        var sampleRows = new IReadOnlyDictionary<string, string>[]
        {
            new Dictionary<string, string> { { "MaSo", "001" }, { "HoTen", "Nguyễn Thị Ánh Tuyết" }, { "GhiChu", "Phòng Tổ chức - Hành chính" } },
            new Dictionary<string, string> { { "MaSo", "002" }, { "HoTen", "Lê Văn Đức" }, { "GhiChu", "Đã kiểm duyệt" } }
        };
        string jsonPath = Path.Combine(dir, "sample.json");
        tabular.WriteJson(jsonPath, sampleRows);
        var jsonRows = tabular.ReadJson(jsonPath);
        check(jsonRows.Count == 2 && jsonRows[0]["MaSo"] == "001" && jsonRows[0]["HoTen"] == "Nguyễn Thị Ánh Tuyết",
            "P1 TabularDataAdapter JSON Vietnamese roundtrip");

        string xlsxPath = Path.Combine(dir, "sample.xlsx");
        tabular.WriteXlsx(xlsxPath, new[] { "MaSo", "HoTen", "GhiChu" }, sampleRows);
        var xlsxRows = tabular.ReadXlsx(xlsxPath);
        check(xlsxRows.Count == 2 && xlsxRows[0]["MaSo"] == "001" && xlsxRows[0]["HoTen"] == "Nguyễn Thị Ánh Tuyết" && xlsxRows[1]["MaSo"] == "002",
            "P1 TabularDataAdapter XLSX Vietnamese and leading-zero 001 roundtrip");

        // BackupService SQLite .db integrity verification
        string dbBackupSrc = Path.Combine(dir, "db-src");
        string dbBackupDst = Path.Combine(dir, "db-bak");
        Directory.CreateDirectory(dbBackupSrc);
        File.Copy(v1Copy, Path.Combine(dbBackupSrc, "app.db"), true);
        var backupSvc = new BackupService();
        backupSvc.CreateBackup(dbBackupSrc, dbBackupDst);
        check(backupSvc.VerifyBackup(dbBackupDst), "P1 BackupService verifies valid SQLite .db integrity");

        string badDbSrc = Path.Combine(dir, "bad-db-src");
        string badDbDst = Path.Combine(dir, "bad-db-bak");
        Directory.CreateDirectory(badDbSrc);
        File.WriteAllText(Path.Combine(badDbSrc, "corrupt.db"), "NOT_A_VALID_SQLITE_FILE");
        backupSvc.CreateBackup(badDbSrc, badDbDst);
        check(!backupSvc.VerifyBackup(badDbDst), "P1 BackupService rejects corrupted SQLite .db");

        // P1-04: ProfileStore offline default & budget 0 (M12, FR-21)
        var profileStore = new ProfileStore(Path.Combine(dir, "profile"));
        UserProfileConfig defCfg = profileStore.Load();
        check(!defCfg.OnlineEnabled && defCfg.ApiBudgetLimit == 0m, "P1 ProfileStore offline default and zero budget");
        defCfg.EmergencyStopHotkey = "Ctrl+Alt+S";
        profileStore.Save(defCfg);
        check(profileStore.Load().EmergencyStopHotkey == "Ctrl+Alt+S", "P1 ProfileStore persistence");

        // P1-02: WindowsTargetProbe & WindowsInputAdapter smoke (M04)
        var probe = new WindowsTargetProbe();
        var wins = probe.FindAsync(new TargetSpec { Application = "" }, CancellationToken.None).GetAwaiter().GetResult();
        check(wins != null, "P1 WindowsTargetProbe enumerates windows");
    }
}
