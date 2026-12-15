using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

namespace Automation.Application
{
    /// <summary>
    /// M01/M13 (NFR-02, NFR-14, TC-22, QA-14): Redacts sensitive strings (CANARY tokens,
    /// passwords, API keys, bearer/session tokens) before logging and detects potential leaks.
    /// </summary>
    public sealed class SensitiveLogRedactor
    {
        private const string RedactedPlaceholder = "[REDACTED]";

        private static readonly Regex CanaryPattern = new Regex(
            @"\bCANARY(?:[_\-][A-Za-z0-9_\-]+|[A-Za-z0-9_\-]*)\b",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private static readonly Regex KeyValueSecretPattern = new Regex(
            @"(?:['""])?\b(password|passwd|pwd|mat_?khau|api[_\-]?key|apikey|access[_\-]?token|refresh[_\-]?token|secret[_\-]?key|session[_\-]?token|client[_\-]?secret|token)\b(?:['""])?\s*([:=])\s*(['""]?)(\[REDACTED\]|[^\s,;'\""}\]]+)\3",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private static readonly Regex BearerTokenPattern = new Regex(
            @"\b(Bearer)\s+([A-Za-z0-9\-._~+/]+=*)",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private static readonly Regex KnownApiKeyPattern = new Regex(
            @"\b(sk-[A-Za-z0-9_\-]{8,}|AIza[0-9A-Za-z_\-]{16,}|ghp_[A-Za-z0-9]{16,}|xox[baprs]-[A-Za-z0-9\-]{10,})\b",
            RegexOptions.CultureInvariant);

        private readonly object gate = new object();
        private readonly List<string> customSecrets = new List<string>();

        public SensitiveLogRedactor()
        {
        }

        public SensitiveLogRedactor(IEnumerable<string> secrets)
        {
            if (secrets != null)
            {
                foreach (string s in secrets)
                {
                    RegisterSecret(s);
                }
            }
        }

        public void RegisterSecret(string secret)
        {
            if (String.IsNullOrWhiteSpace(secret)) return;
            string trimmed = secret.Trim();
            lock (gate)
            {
                for (int i = 0; i < customSecrets.Count; i++)
                {
                    if (String.Equals(customSecrets[i], trimmed, StringComparison.OrdinalIgnoreCase))
                        return;
                }
                customSecrets.Add(trimmed);
            }
        }

        public string Redact(string text)
        {
            if (String.IsNullOrEmpty(text)) return text;

            string result = text;
            List<string> snapshot;
            lock (gate)
            {
                snapshot = new List<string>(customSecrets);
            }

            for (int i = 0; i < snapshot.Count; i++)
            {
                string secret = snapshot[i];
                if (!String.IsNullOrEmpty(secret))
                {
                    result = Regex.Replace(
                        result,
                        Regex.Escape(secret),
                        RedactedPlaceholder,
                        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
                }
            }

            result = CanaryPattern.Replace(result, RedactedPlaceholder);
            result = BearerTokenPattern.Replace(result, delegate(Match m)
            {
                return m.Groups[1].Value + " " + RedactedPlaceholder;
            });
            result = KeyValueSecretPattern.Replace(result, delegate(Match m)
            {
                string val = m.Groups[4].Value;
                if (String.Equals(val, RedactedPlaceholder, StringComparison.Ordinal))
                    return m.Value;
                string quote = m.Groups[3].Value;
                return m.Groups[1].Value + m.Groups[2].Value + quote + RedactedPlaceholder + quote;
            });
            result = KnownApiKeyPattern.Replace(result, RedactedPlaceholder);

            return result;
        }

        public IReadOnlyList<string> DetectLeaks(string text)
        {
            var leaks = new List<string>();
            if (String.IsNullOrEmpty(text)) return leaks;

            List<string> snapshot;
            lock (gate)
            {
                snapshot = new List<string>(customSecrets);
            }

            for (int i = 0; i < snapshot.Count; i++)
            {
                if (text.IndexOf(snapshot[i], StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    leaks.Add("RegisteredSecret");
                    break;
                }
            }

            if (CanaryPattern.IsMatch(text))
                leaks.Add("CanaryToken");

            MatchCollection kvMatches = KeyValueSecretPattern.Matches(text);
            for (int i = 0; i < kvMatches.Count; i++)
            {
                string val = kvMatches[i].Groups[4].Value;
                if (!String.Equals(val, RedactedPlaceholder, StringComparison.Ordinal))
                {
                    leaks.Add("KeyValueSecret:" + kvMatches[i].Groups[1].Value);
                    break;
                }
            }

            MatchCollection bearerMatches = BearerTokenPattern.Matches(text);
            for (int i = 0; i < bearerMatches.Count; i++)
            {
                string val = bearerMatches[i].Groups[2].Value;
                if (!String.Equals(val, RedactedPlaceholder, StringComparison.Ordinal))
                {
                    leaks.Add("BearerToken");
                    break;
                }
            }

            if (KnownApiKeyPattern.IsMatch(text))
                leaks.Add("KnownApiKey");

            return leaks;
        }

        public bool ContainsSensitiveData(string text)
        {
            return DetectLeaks(text).Count > 0;
        }
    }

    public sealed class RetentionCleanResult
    {
        public int ScannedCount { get; set; }
        public int DeletedCount { get; set; }
        public int KeptCount { get; set; }
        public List<string> DeletedFiles { get; set; }
        public List<string> KeptFiles { get; set; }

        public RetentionCleanResult()
        {
            DeletedFiles = new List<string>();
            KeptFiles = new List<string>();
        }
    }

    /// <summary>
    /// M13 (NFR-03, TC-23): Cleans temporary artifacts (screenshots, OCR temp files, logs)
    /// older than retentionDays relative to a deterministic UTC timestamp while preserving newer files.
    /// </summary>
    public sealed class RetentionCleaner
    {
        public RetentionCleanResult Clean(string directoryPath, int retentionDays)
        {
            return Clean(directoryPath, retentionDays, DateTime.UtcNow, null, false);
        }

        public RetentionCleanResult Clean(
            string directoryPath,
            int retentionDays,
            DateTime nowUtc,
            IEnumerable<string> allowedExtensions = null,
            bool recursive = false)
        {
            if (retentionDays < 0)
                throw new ArgumentOutOfRangeException("retentionDays", "Retention days must be non-negative.");

            var result = new RetentionCleanResult();
            if (String.IsNullOrWhiteSpace(directoryPath) || !Directory.Exists(directoryPath))
                return result;

            HashSet<string> extFilter = null;
            if (allowedExtensions != null)
            {
                extFilter = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (string ext in allowedExtensions)
                {
                    if (String.IsNullOrWhiteSpace(ext)) continue;
                    string cleaned = ext.Trim();
                    if (!cleaned.StartsWith(".", StringComparison.Ordinal))
                        cleaned = "." + cleaned;
                    extFilter.Add(cleaned);
                }
            }

            DateTime cutoffUtc = nowUtc.ToUniversalTime().AddDays(-retentionDays);
            SearchOption option = recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
            string[] files = Directory.GetFiles(directoryPath, "*", option);

            for (int i = 0; i < files.Length; i++)
            {
                string file = files[i];
                if (extFilter != null && extFilter.Count > 0)
                {
                    string fileExt = Path.GetExtension(file) ?? "";
                    if (!extFilter.Contains(fileExt)) continue;
                }

                result.ScannedCount++;
                DateTime lastWriteUtc = File.GetLastWriteTimeUtc(file);
                if (lastWriteUtc < cutoffUtc)
                {
                    File.Delete(file);
                    result.DeletedCount++;
                    result.DeletedFiles.Add(file);
                }
                else
                {
                    result.KeptCount++;
                    result.KeptFiles.Add(file);
                }
            }

            return result;
        }
    }
}
