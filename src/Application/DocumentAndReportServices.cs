using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Automation.Domain;

namespace Automation.Application
{
    public sealed class DateFieldValidationResult
    {
        public string FieldName { get; set; }
        public string RawValue { get; set; }
        public string SourceRef { get; set; }
        public bool Verified { get; set; }
        public bool NeedsReview { get; set; }
        public FieldState State { get; set; }
        public DateTime? ParsedDate { get; set; }
        public string Reason { get; set; }
    }

    /// <summary>
    /// M05/M06 (FR-10..FR-12, FR-22): Extracts fields from text via Regex patterns while preserving source.
    /// </summary>
    public sealed class DocumentIntake
    {
        public DateFieldValidationResult ValidateDateField(string fieldName, string rawValue, string sourceRef = null)
        {
            string trimmed = rawValue != null ? rawValue.Trim() : "";
            string safeName = fieldName ?? "";

            if (String.IsNullOrWhiteSpace(trimmed))
            {
                return new DateFieldValidationResult
                {
                    FieldName = safeName,
                    RawValue = rawValue,
                    SourceRef = sourceRef,
                    Verified = false,
                    NeedsReview = true,
                    State = FieldState.Review,
                    ParsedDate = null,
                    Reason = "Trường ngày '" + safeName + "' bị trống, cần người dùng rà soát."
                };
            }

            DateTime parsed;
            if (DateTime.TryParseExact(trimmed, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed))
            {
                return new DateFieldValidationResult
                {
                    FieldName = safeName,
                    RawValue = trimmed,
                    SourceRef = sourceRef,
                    Verified = true,
                    NeedsReview = false,
                    State = FieldState.Valid,
                    ParsedDate = parsed,
                    Reason = "Hợp lệ."
                };
            }

            return new DateFieldValidationResult
            {
                FieldName = safeName,
                RawValue = trimmed,
                SourceRef = sourceRef,
                Verified = false,
                NeedsReview = true,
                State = FieldState.Review,
                ParsedDate = null,
                Reason = "Ngày '" + trimmed + "' ở trường '" + safeName + "' không tồn tại hoặc không đúng định dạng dd/MM/yyyy, chuyển trạng thái chờ soát."
            };
        }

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

        public string CreateWorkingCopy(string sourcePath, string workingDirectory)
        {
            if (String.IsNullOrWhiteSpace(sourcePath) || !File.Exists(sourcePath))
                throw new FileNotFoundException("Source document not found.", sourcePath);
            if (String.IsNullOrWhiteSpace(workingDirectory))
                throw new ArgumentException("Working directory is required.", "workingDirectory");

            string fullSource = Path.GetFullPath(sourcePath);
            string fullWorkDir = Path.GetFullPath(workingDirectory);
            Directory.CreateDirectory(fullWorkDir);

            string fileName = Path.GetFileName(fullSource);
            string baseName = Path.GetFileNameWithoutExtension(fullSource);
            string ext = Path.GetExtension(fullSource);
            string destPath = Path.Combine(fullWorkDir, fileName);

            int suffix = 1;
            while (File.Exists(destPath) || String.Equals(fullSource, destPath, StringComparison.OrdinalIgnoreCase))
            {
                destPath = Path.Combine(fullWorkDir, baseName + " (" + suffix + ")" + ext);
                suffix++;
            }

            File.Copy(fullSource, destPath, false);
            return destPath;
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

        public string RenderForReview(string template, IReadOnlyDictionary<string, string> verifiedFields, out List<string> missingFields)
        {
            if (template == null) throw new ArgumentNullException("template");
            var missing = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            string result = Regex.Replace(template, @"\{\{\s*([A-Za-z0-9_.-]+)\s*\}\}", delegate(Match m)
            {
                string key = m.Groups[1].Value;
                string val;
                if (verifiedFields == null || !verifiedFields.TryGetValue(key, out val) || String.IsNullOrWhiteSpace(val))
                {
                    if (seen.Add(key)) missing.Add(key);
                    return "[CHỜ SOÁT: " + key + "]";
                }
                return val;
            });

            missingFields = missing;
            return result;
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
            List<ReportMetricRow> effective = GetEffectiveRows(draft);
            var totals = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
            foreach (ReportMetricRow row in effective)
            {
                decimal current;
                totals.TryGetValue(row.Metric, out current);
                totals[row.Metric] = current + row.Value;
            }
            return totals;
        }

        public string CalculateRatio(decimal numerator, decimal denominator)
        {
            if (denominator == 0m) return "Chưa tính được";
            decimal ratio = numerator / denominator;
            return ratio.ToString("0.##", CultureInfo.InvariantCulture);
        }

        public string BuildMarkdownReport(ReportDraft draft)
        {
            if (draft == null) throw new ArgumentNullException("draft");
            List<ReportMetricRow> effective = GetEffectiveRows(draft);
            var totals = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
            var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (ReportMetricRow row in effective)
            {
                decimal current;
                totals.TryGetValue(row.Metric, out current);
                totals[row.Metric] = current + row.Value;

                int count;
                counts.TryGetValue(row.Metric, out count);
                counts[row.Metric] = count + 1;
            }

            var sb = new StringBuilder();
            sb.AppendLine("# Báo cáo tổng hợp · Kỳ " + (draft.PeriodKey ?? ""));
            sb.AppendLine("- Đơn vị: " + (draft.Unit ?? ""));
            sb.AppendLine("- Phiên bản mẫu: " + (draft.TemplateVersion ?? "1.0"));
            sb.AppendLine();
            sb.AppendLine("| Chỉ tiêu | Tổng giá trị | Số nguồn đối chiếu |");
            sb.AppendLine("|---|---:|---:|");
            foreach (KeyValuePair<string, decimal> kv in totals)
            {
                int count;
                counts.TryGetValue(kv.Key, out count);
                sb.AppendLine("| " + kv.Key + " | " + kv.Value.ToString("0.##", CultureInfo.InvariantCulture) + " | " + count + " |");
            }
            return sb.ToString();
        }

        private static List<ReportMetricRow> GetEffectiveRows(ReportDraft draft)
        {
            var deduped = new List<ReportMetricRow>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (draft.Sources == null) return deduped;

            foreach (ReportMetricRow row in draft.Sources)
            {
                if (row == null || String.IsNullOrWhiteSpace(row.Metric)) continue;
                if (!String.IsNullOrWhiteSpace(row.SourceKey))
                {
                    string key = row.Metric.Trim().ToLowerInvariant() + "|" + row.SourceKey.Trim().ToLowerInvariant();
                    if (!seen.Add(key)) continue;
                }
                deduped.Add(row);
            }

            var closingMaxPeriod = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (ReportMetricRow row in deduped)
            {
                if (!row.IsClosingBalance) continue;
                string period = row.PeriodOrder ?? "";
                string currentMax;
                if (!closingMaxPeriod.TryGetValue(row.Metric, out currentMax) ||
                    String.Compare(period, currentMax, StringComparison.Ordinal) > 0)
                {
                    closingMaxPeriod[row.Metric] = period;
                }
            }

            var result = new List<ReportMetricRow>();
            foreach (ReportMetricRow row in deduped)
            {
                string maxPeriod;
                if (closingMaxPeriod.TryGetValue(row.Metric, out maxPeriod))
                {
                    if (!String.Equals(row.PeriodOrder ?? "", maxPeriod, StringComparison.Ordinal))
                        continue;
                }
                result.Add(row);
            }
            return result;
        }
    }
}
