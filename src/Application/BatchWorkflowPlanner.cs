using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Automation.Domain;

namespace Automation.Application
{
    public enum BatchRowStatus { Pending, InFlight, Unknown, Confirmed, Failed }
    public enum BatchSessionStatus { Ready, Running, Paused, Review, Completed, Stopped }

    public sealed class BatchRowRecord
    {
        public int Index { get; set; }
        public string Preview { get; set; }
        public BatchRowStatus Status { get; set; }
        public string Message { get; set; }
    }

    public sealed class BatchSessionState
    {
        public string SessionId { get; set; }
        public string WorkflowId { get; set; }
        public string WorkflowName { get; set; }
        public string DataFilePath { get; set; }
        public BatchSessionStatus Status { get; set; }
        public DateTime UpdatedUtc { get; set; }
        public Dictionary<string, string> StepColumnMap { get; set; }
        public List<BatchRowRecord> Rows { get; set; }

        public BatchSessionState()
        {
            StepColumnMap = new Dictionary<string, string>();
            Rows = new List<BatchRowRecord>();
        }
    }

    /// <summary>
    /// SCR-01/04/05: Binds Excel/CSV/JSON row values into a workflow's steps via
    /// either explicit step-index -> column mapping or {{ColumnName}} placeholders.
    /// </summary>
    public static class BatchWorkflowPlanner
    {
        private static readonly Regex PlaceholderRegex = new Regex(@"\{\{\s*([^{}]+?)\s*\}\}", RegexOptions.Compiled);

        public static WorkflowMetadata BindWorkflowForRow(
            WorkflowMetadata template,
            IReadOnlyDictionary<string, string> row,
            IDictionary<int, string> stepColumnMap)
        {
            if (template == null) throw new ArgumentNullException("template");
            var clone = new WorkflowMetadata
            {
                Id = template.Id,
                Name = template.Name,
                Description = template.Description,
                FilePath = template.FilePath,
                VersionHash = template.VersionHash,
                UpdatedUtc = template.UpdatedUtc,
                Steps = new List<Step>()
            };

            var lookup = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (row != null)
            {
                foreach (KeyValuePair<string, string> kv in row)
                    lookup[(kv.Key ?? "").Trim()] = kv.Value ?? "";
            }

            if (template.Steps == null) return clone;
            for (int i = 0; i < template.Steps.Count; i++)
            {
                Step src = template.Steps[i];
                if (src == null) continue;
                string value = src.ValueTemplate ?? "";
                string mappedCol;
                string colVal;
                if (stepColumnMap != null && stepColumnMap.TryGetValue(i, out mappedCol)
                    && !String.IsNullOrWhiteSpace(mappedCol) && lookup.TryGetValue(mappedCol.Trim(), out colVal))
                {
                    value = colVal;
                }
                else if (value.IndexOf("{{", StringComparison.Ordinal) >= 0)
                {
                    value = PlaceholderRegex.Replace(value, delegate(Match m)
                    {
                        string key = m.Groups[1].Value.Trim();
                        string replacement;
                        return lookup.TryGetValue(key, out replacement) ? replacement : m.Value;
                    });
                }

                clone.Steps.Add(new Step
                {
                    Key = src.Key,
                    ValueTemplate = value,
                    HasExternalEffect = src.HasExternalEffect,
                    Enabled = src.Enabled,
                    RetryLimit = src.RetryLimit,
                    Target = src.Target == null ? null : new TargetSpec
                    {
                        Application = src.Target.Application,
                        Selector = src.Target.Selector
                    }
                });
            }
            return clone;
        }

        public static bool IsTextBindableStep(Step step)
        {
            if (step == null || step.Enabled == false) return false;
            string sel = step.Target != null ? (step.Target.Selector ?? "") : "";
            string val = step.ValueTemplate ?? "";
            if (val.IndexOf("{{", StringComparison.Ordinal) >= 0) return true;
            if (sel.EndsWith(":Text", StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        public static string FormatRowPreview(int index, IReadOnlyDictionary<string, string> row)
        {
            var parts = new List<string>();
            if (row != null)
            {
                int taken = 0;
                foreach (KeyValuePair<string, string> kv in row)
                {
                    if (taken >= 3) break;
                    string v = (kv.Value ?? "").Replace("\r", " ").Replace("\n", " ").Trim();
                    if (v.Length > 28) v = v.Substring(0, 25) + "…";
                    parts.Add(kv.Key + "=" + v);
                    taken++;
                }
            }
            return "Dòng " + (index + 1) + (parts.Count > 0 ? " · " + String.Join(" | ", parts) : "");
        }

        public static bool ReconcileUnknownRow(BatchSessionState session, int rowIndex, bool alreadyEntered)
        {
            if (session == null || rowIndex < 0 || rowIndex >= session.Rows.Count) return false;
            BatchRowRecord rec = session.Rows[rowIndex];
            if (rec.Status != BatchRowStatus.Unknown) return false;
            rec.Status = alreadyEntered ? BatchRowStatus.Confirmed : BatchRowStatus.Pending;
            rec.Message = alreadyEntered ? "Người dùng xác nhận đã nhập." : "Chờ chạy lại theo yêu cầu.";
            bool anyUnknown = false;
            bool anyPending = false;
            for (int i = 0; i < session.Rows.Count; i++)
            {
                if (session.Rows[i].Status == BatchRowStatus.Unknown) anyUnknown = true;
                if (session.Rows[i].Status == BatchRowStatus.Pending) anyPending = true;
            }
            session.Status = anyUnknown ? BatchSessionStatus.Review : (anyPending ? BatchSessionStatus.Paused : BatchSessionStatus.Completed);
            session.UpdatedUtc = DateTime.UtcNow;
            return true;
        }
    }
}
