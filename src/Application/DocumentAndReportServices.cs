using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Automation.Domain;

namespace Automation.Application
{
    /// <summary>
    /// M05/M06 (FR-10..FR-12, FR-22): Extracts fields from text via Regex patterns while preserving source.
    /// </summary>
    public sealed class DocumentIntake
    {
        public IReadOnlyDictionary<string, string> ExtractFields(string sourceText, IReadOnlyDictionary<string, string> regexPatterns)
        {
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (String.IsNullOrEmpty(sourceText) || regexPatterns == null) return result;

            foreach (KeyValuePair<string, string> kv in regexPatterns)
            {
                Match m = Regex.Match(sourceText, kv.Value, RegexOptions.Multiline | RegexOptions.CultureInvariant);
                if (m.Success)
                {
                    result[kv.Key] = m.Groups.Count > 1 ? m.Groups[1].Value.Trim() : m.Value.Trim();
                }
            }
            return result;
        }
    }

    /// <summary>
    /// M05/M06 (FR-23): Renders templates using verified fields only.
    /// </summary>
    public sealed class TemplateRenderer
    {
        public string Render(string template, IReadOnlyDictionary<string, string> verifiedFields)
        {
            if (template == null) throw new ArgumentNullException("template");
            if (verifiedFields == null) return template;

            return Regex.Replace(template, @"\{\{\s*([A-Za-z0-9_.-]+)\s*\}\}", delegate(Match m)
            {
                string key = m.Groups[1].Value;
                string val;
                if (!verifiedFields.TryGetValue(key, out val))
                    throw new InvalidOperationException("Missing verified field for template placeholder: " + key);
                return val ?? "";
            });
        }
    }

    /// <summary>
    /// M05/M06 (FR-24): Aggregates metrics with source traceability and builds summary reports.
    /// </summary>
    public sealed class ReportBuilder
    {
        public IReadOnlyDictionary<string, decimal> AggregateByMetric(ReportDraft draft)
        {
            if (draft == null) throw new ArgumentNullException("draft");
            var totals = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
            foreach (ReportMetricRow row in draft.Sources)
            {
                if (String.IsNullOrWhiteSpace(row.Metric)) continue;
                decimal current;
                totals.TryGetValue(row.Metric, out current);
                totals[row.Metric] = current + row.Value;
            }
            return totals;
        }

        public string BuildMarkdownReport(ReportDraft draft)
        {
            var totals = AggregateByMetric(draft);
            var sb = new StringBuilder();
            sb.AppendLine("# Báo cáo tổng hợp · Kỳ " + (draft.PeriodKey ?? ""));
            sb.AppendLine("- Đơn vị: " + (draft.Unit ?? ""));
            sb.AppendLine("- Phiên bản mẫu: " + (draft.TemplateVersion ?? "1.0"));
            sb.AppendLine();
            sb.AppendLine("| Chỉ tiêu | Tổng giá trị | Số nguồn đối chiếu |");
            sb.AppendLine("|---|---:|---:|");
            foreach (KeyValuePair<string, decimal> kv in totals)
            {
                int count = 0;
                foreach (ReportMetricRow r in draft.Sources)
                {
                    if (String.Equals(r.Metric, kv.Key, StringComparison.OrdinalIgnoreCase)) count++;
                }
                sb.AppendLine("| " + kv.Key + " | " + kv.Value.ToString("0.##", CultureInfo.InvariantCulture) + " | " + count + " |");
            }
            return sb.ToString();
        }
    }
}
