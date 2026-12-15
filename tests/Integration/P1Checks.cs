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

        // P1-04: TabularDataAdapter CSV UTF-8 (M05, FR-08)
        var tabular = new TabularDataAdapter();
        string csvPath = Path.Combine(dir, "sample.csv");
        tabular.WriteCsv(csvPath, new[] { "MaHoSo", "HoTen" }, new[]
        {
            (IReadOnlyDictionary<string, string>)new Dictionary<string, string> { { "MaHoSo", "HS-01" }, { "HoTen", "Trần Thị Bình, Phòng A" } }
        });
        var rows = tabular.ReadCsv(csvPath);
        check(rows.Count == 1 && rows[0]["HoTen"] == "Trần Thị Bình, Phòng A", "P1 TabularDataAdapter CSV Vietnamese roundtrip");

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
