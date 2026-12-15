using System;
using System.Collections.Generic;
using System.IO;
using Automation.Application;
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

        // M05/M06 DocumentIntake, TemplateRenderer, ReportBuilder (FR-22..FR-24)
        var intake = new DocumentIntake();
        var fields = intake.ExtractFields("Số văn bản: 123/UBND-VP\nNgày ký: 15/12/2026", new Dictionary<string, string>
        {
            { "SoVanBan", @"Số văn bản:\s*([^\r\n]+)" },
            { "NgayKy", @"Ngày ký:\s*([0-9/]+)" }
        });
        check(fields["SoVanBan"] == "123/UBND-VP" && fields["NgayKy"] == "15/12/2026", "P2 DocumentIntake regex extraction");

        var renderer = new TemplateRenderer();
        string rendered = renderer.Render("Văn bản {{SoVanBan}} ban hành ngày {{NgayKy}}", fields);
        check(rendered == "Văn bản 123/UBND-VP ban hành ngày 15/12/2026", "P2 TemplateRenderer renders verified fields");

        var reportBuilder = new ReportBuilder();
        var draft = new ReportDraft { Id = "d1", PeriodKey = "2026-12", Unit = "Phòng Tổng hợp", TemplateVersion = "2.0" };
        draft.Sources.Add(new ReportMetricRow { Metric = "HoSoDaXuLy", SourceKey = "S1", RecordId = "R1", Value = 12m });
        draft.Sources.Add(new ReportMetricRow { Metric = "HoSoDaXuLy", SourceKey = "S2", RecordId = "R2", Value = 8m });
        var totals = reportBuilder.AggregateByMetric(draft);
        string md = reportBuilder.BuildMarkdownReport(draft);
        check(totals["HoSoDaXuLy"] == 20m && md.Contains("| HoSoDaXuLy | 20 | 2 |"), "P2 ReportBuilder aggregates with source count");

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
}
