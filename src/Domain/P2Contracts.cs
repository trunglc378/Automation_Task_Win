using System;
using System.Collections.Generic;

namespace Automation.Domain
{
    public enum TriggerKind { Manual, Time, File }
    public enum TaskDispatchStatus { Dispatched, DeferredLocked, SkippedDuplicate, NotDue }

    public sealed class KnowledgeEntry
    {
        public string QuestionKey { get; set; }
        public string SourceRef { get; set; }
        public int Revision { get; set; }
        public string Answer { get; set; }
        public bool Verified { get; set; }
    }

    public sealed class PersonalTask
    {
        public string Id { get; set; }
        public string WorkflowId { get; set; }
        public string Title { get; set; }
        public DateTime? DueAtUtc { get; set; }
        public TriggerKind TriggerKind { get; set; }
        public string TriggerValue { get; set; }
        public bool NeedsUi { get; set; }
    }

    public sealed class TaskDispatchResult
    {
        public TaskDispatchStatus Status { get; set; }
        public string RunId { get; set; }
        public string Message { get; set; }
    }

    public sealed class ReportMetricRow
    {
        public string Metric { get; set; }
        public string SourceKey { get; set; }
        public string RecordId { get; set; }
        public decimal Value { get; set; }
        public bool IsClosingBalance { get; set; }
        public string PeriodOrder { get; set; }
    }

    public sealed class ReportDraft
    {
        public string Id { get; set; }
        public string PeriodKey { get; set; }
        public string Unit { get; set; }
        public string TemplateVersion { get; set; }
        public List<ReportMetricRow> Sources { get; set; }

        public ReportDraft()
        {
            Sources = new List<ReportMetricRow>();
        }
    }
}
