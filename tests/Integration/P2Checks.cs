using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Automation.Application;
using Automation.Application.Ports;
using Automation.Domain;
using Automation.Infrastructure;

static class P2Checks
{
    public static void Run(string dir, Action<bool, string> check)
    {
        // M07 KnowledgeStore (FR-25)
        var kb = new KnowledgeStore();
        kb.AddOrUpdate(new KnowledgeEntry { QuestionKey = "Q1", SourceRef = "ND30", Revision = 1, Answer = "Đáp án cũ", Verified = true });
        kb.AddOrUpdate(new KnowledgeEntry { QuestionKey = "Q1", SourceRef = "ND30", Revision = 2, Answer = "Đáp án mới", Verified = true });
        kb.AddOrUpdate(new KnowledgeEntry { QuestionKey = "Q1", SourceRef = "Draft", Revision = 3, Answer = "Chưa duyệt", Verified = false });
        KnowledgeEntry latest = kb.GetLatestVerified("Q1");
        check(latest != null && latest.Revision == 2 && latest.Answer == "Đáp án mới", "P2 KnowledgeStore returns latest verified revision");
        string kbFile = Path.Combine(dir, "kb.txt");
        kb.ExportToFile(kbFile);
        var kb2 = new KnowledgeStore();
        int imported = kb2.ImportFromFile(kbFile);
        check(imported == 3 && kb2.Search("ND30", true).Count == 2, "P2 KnowledgeStore export/import and search");
        check(kb.HasVerifiedConflict("Q1"), "P2 KnowledgeStore detects verified conflict on differing answers");
        var kbSingle = new KnowledgeStore();
        kbSingle.AddOrUpdate(new KnowledgeEntry { QuestionKey = "Q2", SourceRef = "S1", Revision = 1, Answer = "Đáp án A", Verified = true });
        kbSingle.AddOrUpdate(new KnowledgeEntry { QuestionKey = "Q2", SourceRef = "S2", Revision = 1, Answer = " đáp án a ", Verified = true });
        check(!kbSingle.HasVerifiedConflict("Q2"), "P2 KnowledgeStore reports no conflict when verified answers match");

        // M05/M06 DocumentIntake, TemplateRenderer, ReportBuilder (FR-22..FR-24)
        var intake = new DocumentIntake();
        var fields = intake.ExtractFields("Số văn bản: 123/UBND-VP\nNgày ký: 15/12/2026", new Dictionary<string, string>
        {
            { "SoVanBan", @"Số văn bản:\s*([^\r\n]+)" },
            { "NgayKy", @"Ngày ký:\s*([0-9/]+)" }
        });
        check(fields["SoVanBan"] == "123/UBND-VP" && fields["NgayKy"] == "15/12/2026", "P2 DocumentIntake regex extraction");

        string origDoc = Path.Combine(dir, "vanban.txt");
        File.WriteAllText(origDoc, "Bản gốc bất biến");
        string workDir = Path.Combine(dir, "work-copies");
        string copy1 = intake.CreateWorkingCopy(origDoc, workDir);
        string copy2 = intake.CreateWorkingCopy(origDoc, workDir);
        string copy3 = intake.CreateWorkingCopy(origDoc, workDir);
        check(File.Exists(copy1) && Path.GetFileName(copy2) == "vanban (1).txt" && Path.GetFileName(copy3) == "vanban (2).txt" &&
              File.ReadAllText(origDoc) == "Bản gốc bất biến", "P2 DocumentIntake CreateWorkingCopy preserves original and auto-renames");

        var renderer = new TemplateRenderer();
        string rendered = renderer.Render("Văn bản {{SoVanBan}} ban hành ngày {{NgayKy}}", fields);
        check(rendered == "Văn bản 123/UBND-VP ban hành ngày 15/12/2026", "P2 TemplateRenderer renders verified fields");

        List<string> missingFields;
        string reviewRendered = renderer.RenderForReview("Văn bản {{SoVanBan}} - Người ký: {{NguoiKy}}", fields, out missingFields);
        check(reviewRendered == "Văn bản 123/UBND-VP - Người ký: [CHỜ SOÁT: NguoiKy]" &&
              missingFields.Count == 1 && missingFields[0] == "NguoiKy", "P2 TemplateRenderer RenderForReview marks missing fields");

        var reportBuilder = new ReportBuilder();
        var draft = new ReportDraft { Id = "d1", PeriodKey = "2026-12", Unit = "Phòng Tổng hợp", TemplateVersion = "2.0" };
        draft.Sources.Add(new ReportMetricRow { Metric = "HoSoDaXuLy", SourceKey = "S1", RecordId = "R1", Value = 12m });
        draft.Sources.Add(new ReportMetricRow { Metric = "HoSoDaXuLy", SourceKey = "S1", RecordId = "R1-DUP", Value = 12m });
        draft.Sources.Add(new ReportMetricRow { Metric = "HoSoDaXuLy", SourceKey = "S2", RecordId = "R2", Value = 8m });
        draft.Sources.Add(new ReportMetricRow { Metric = "TonCuoiKy", SourceKey = "P10", RecordId = "R3", Value = 100m, IsClosingBalance = true, PeriodOrder = "2026-10" });
        draft.Sources.Add(new ReportMetricRow { Metric = "TonCuoiKy", SourceKey = "P11", RecordId = "R4", Value = 120m, IsClosingBalance = true, PeriodOrder = "2026-11" });
        draft.Sources.Add(new ReportMetricRow { Metric = "TonCuoiKy", SourceKey = "P12", RecordId = "R5", Value = 95m, IsClosingBalance = true, PeriodOrder = "2026-12" });
        var totals = reportBuilder.AggregateByMetric(draft);
        string md = reportBuilder.BuildMarkdownReport(draft);
        check(totals["HoSoDaXuLy"] == 20m && md.Contains("| HoSoDaXuLy | 20 | 2 |"), "P2 ReportBuilder deduplicates by (Metric, SourceKey)");
        check(totals["TonCuoiKy"] == 95m && md.Contains("| TonCuoiKy | 95 | 1 |"), "P2 ReportBuilder takes latest period only for closing balance");
        check(reportBuilder.CalculateRatio(10m, 0m) == "Chưa tính được" && reportBuilder.CalculateRatio(15m, 20m) == "0.75", "P2 ReportBuilder CalculateRatio handles zero denominator");

        // M02/M12 WorkflowPackageService dependency check (FR-18)
        var pkgService = new WorkflowPackageService();
        var wfMeta = new WorkflowMetadata
        {
            Id = "wf-dep",
            Name = "Quy trình có phụ thuộc",
            Dependencies = new List<string> { "excel", "win32" },
            Steps = new List<Step> { new Step { Key = "s1", ValueTemplate = "ok" } }
        };
        string pkgPath = Path.Combine(dir, "wf-dep.satwpkg");
        PackageManifest manifest = pkgService.ExportPackage(wfMeta, pkgPath);
        check(manifest.Dependencies.Count == 2 && File.ReadAllText(pkgPath).Contains("DEPS=excel,win32"), "P2 WorkflowPackageService exports DEPS in manifest");
        bool blockedMissingDep = false;
        try { pkgService.ImportPackage(pkgPath, new[] { "win32" }); }
        catch (InvalidOperationException) { blockedMissingDep = true; }
        check(blockedMissingDep, "P2 WorkflowPackageService blocks import when dependency is missing");
        WorkflowMetadata importedWf = pkgService.ImportPackage(pkgPath, new[] { "win32", "excel" });
        check(importedWf != null && importedWf.Dependencies.Count == 2, "P2 WorkflowPackageService imports when dependencies are satisfied");
        WorkflowMetadata importedLegacy = pkgService.ImportPackage(pkgPath);
        check(importedLegacy != null && importedLegacy.Id == "wf-dep", "P2 WorkflowPackageService keeps 1-arg ImportPackage compatible");

        // M03 ExecutionCoordinator: Enabled=false, RetryLimit, DesktopLease, EmergencyStop releaseHeldInputs
        var lease = new DesktopLease();
        bool heldDuringRun = false;
        bool inputsReleased = false;
        var adapter = new StubWorkflowAdapter(delegate(BoundStep bs, int callCount)
        {
            if (lease.IsHeld) heldDuringRun = true;
            if (bs.Step.Key == "retry-step" && callCount <= 2)
                return StepOutcome.Of(OutcomeKind.Failed, "Transient failure");
            return StepOutcome.Of(OutcomeKind.Confirmed, "OK");
        });
        adapter.Definition = new WorkflowDefinition
        {
            Steps = new[]
            {
                new Step { Key = "disabled-step", Enabled = false, ValueTemplate = "skip" },
                new Step { Key = "retry-step", Enabled = true, RetryLimit = 2, HasExternalEffect = false, ValueTemplate = "go" }
            }
        };
        var coord = new ExecutionCoordinator(new StubRunRepository(), adapter, null, null, lease, delegate { inputsReleased = true; });
        var spec = new RunSpec
        {
            RunId = "run-p2-enh",
            PathRef = "mem",
            VersionHash = "v1",
            Records = new[] { new RecordInput { RecordId = "rec1", RecordKey = "k1", Variables = new Dictionary<string, string>() } }
        };
        RunSnapshot snap = coord.StartAsync(spec, RunMode.Continuous, CancellationToken.None).GetAwaiter().GetResult();
        check(snap.State == RunState.Completed && snap.Confirmed == 1 && !adapter.ExecutedKeys.Contains("disabled-step"),
            "P2 ExecutionCoordinator skips disabled step and retries non-external step up to RetryLimit");
        check(adapter.CallsFor("retry-step") == 3, "P2 ExecutionCoordinator executed retry-step 3 times (1 + 2 retries)");
        check(heldDuringRun && !lease.IsHeld, "P2 ExecutionCoordinator holds DesktopLease while running and releases after completion");
        coord.EmergencyStopAsync("run-p2-enh").GetAwaiter().GetResult();
        check(inputsReleased, "P2 ExecutionCoordinator EmergencyStopAsync invokes releaseHeldInputs");

        // M11 TaskSchedulerService (FR-31)
        bool unlocked = false;
        var scheduler = new TaskSchedulerService(delegate { return unlocked; });
        scheduler.Register(new PersonalTask { Id = "t1", WorkflowId = "wf1", Title = "Báo cáo sáng", TriggerKind = TriggerKind.Time, TriggerValue = "08:00", NeedsUi = true });
        TaskDispatchResult rLocked = scheduler.TryTrigger("t1", "2026-12-15");
        check(rLocked.Status == TaskDispatchStatus.DeferredLocked, "P2 TaskScheduler defers UI task when workstation locked");
        unlocked = true;
        TaskDispatchResult rOk = scheduler.TryTrigger("t1", "2026-12-15");
        TaskDispatchResult rDup = scheduler.TryTrigger("t1", "2026-12-15");
        check(rOk.Status == TaskDispatchStatus.Dispatched && rDup.Status == TaskDispatchStatus.SkippedDuplicate, "P2 TaskScheduler dispatches once and deduplicates occurrence");

        // M12 BackupService (FR-33)
        string srcDir = Path.Combine(dir, "bk-src");
        string bkDir = Path.Combine(dir, "bk-out");
        string resDir = Path.Combine(dir, "bk-restore");
        Directory.CreateDirectory(srcDir);
        File.WriteAllText(Path.Combine(srcDir, "data.txt"), "Dữ liệu quan trọng");
        var backup = new BackupService();
        backup.CreateBackup(srcDir, bkDir);
        check(backup.VerifyBackup(bkDir), "P2 BackupService verifies intact backup");
        backup.RestoreBackup(bkDir, resDir);
        check(File.ReadAllText(Path.Combine(resDir, "data.txt")) == "Dữ liệu quan trọng", "P2 BackupService restores intact backup");
        File.WriteAllText(Path.Combine(bkDir, "data.txt"), "Hỏng");
        check(!backup.VerifyBackup(bkDir), "P2 BackupService detects corrupted backup");
    }

    private sealed class StubRunRepository : IRunRepository
    {
        public Task InitializeRunAsync(RunSpec spec, RunSnapshot snapshot, CancellationToken ct) { return Task.FromResult(0); }
        public Task SaveRunAsync(RunSnapshot snapshot, CancellationToken ct) { return Task.FromResult(0); }
        public Task<bool> MarkInFlightAsync(string runId, string recordId, string stepKey, RecordState expectedState, CancellationToken ct) { return Task.FromResult(true); }
        public Task<bool> RecordOutcomeAsync(StepContext context, StepOutcome outcome, RecordState expectedState, CancellationToken ct) { return Task.FromResult(true); }
        public Task<RunSnapshot> LoadRecoveryAsync(string runId, CancellationToken ct) { return Task.FromResult<RunSnapshot>(null); }
    }

    private sealed class StubWorkflowAdapter : IWorkflowAdapter
    {
        private readonly Func<BoundStep, int, StepOutcome> handler;
        private readonly Dictionary<string, int> counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        public List<string> ExecutedKeys = new List<string>();
        public WorkflowDefinition Definition { get; set; }

        public StubWorkflowAdapter(Func<BoundStep, int, StepOutcome> handler) { this.handler = handler; }

        public int CallsFor(string key)
        {
            int c;
            return counts.TryGetValue(key, out c) ? c : 0;
        }

        public Task<WorkflowDefinition> LoadAsync(string pathRef, string versionHash, CancellationToken ct) { return Task.FromResult(Definition); }
        public Task<ValidationResult> ValidateAsync(WorkflowDefinition definition, DependencySet dependencies, CancellationToken ct)
        {
            return Task.FromResult(new ValidationResult { IsValid = true, Message = "OK" });
        }

        public Task<StepOutcome> ExecuteAsync(BoundStep boundStep, VerifiedTarget verifiedTarget, CancellationToken ct)
        {
            ExecutedKeys.Add(boundStep.Step.Key);
            int c;
            counts.TryGetValue(boundStep.Step.Key, out c);
            c++;
            counts[boundStep.Step.Key] = c;
            return Task.FromResult(handler(boundStep, c));
        }
    }
}
