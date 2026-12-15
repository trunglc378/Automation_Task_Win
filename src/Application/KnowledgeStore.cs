using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Automation.Domain;

namespace Automation.Application
{
    /// <summary>
    /// M07 (FR-25): Offline knowledge store with source, revision, verification, search, deduplication and export/import.
    /// </summary>
    public sealed class KnowledgeStore
    {
        private readonly object gate = new object();
        private readonly Dictionary<string, KnowledgeEntry> entries = new Dictionary<string, KnowledgeEntry>(StringComparer.OrdinalIgnoreCase);

        private static string CompositeKey(string questionKey, string sourceRef, int revision)
        {
            return (questionKey ?? "").Trim().ToLowerInvariant() + "|" + (sourceRef ?? "").Trim().ToLowerInvariant() + "|" + revision;
        }

        public bool AddOrUpdate(KnowledgeEntry entry)
        {
            if (entry == null) throw new ArgumentNullException("entry");
            if (String.IsNullOrWhiteSpace(entry.QuestionKey)) throw new ArgumentException("QuestionKey required.");
            if (String.IsNullOrWhiteSpace(entry.SourceRef)) throw new ArgumentException("SourceRef required.");
            if (entry.Revision <= 0) throw new ArgumentOutOfRangeException("entry", "Revision must be > 0.");

            string key = CompositeKey(entry.QuestionKey, entry.SourceRef, entry.Revision);
            lock (gate)
            {
                bool existed = entries.ContainsKey(key);
                entries[key] = new KnowledgeEntry
                {
                    QuestionKey = entry.QuestionKey.Trim(),
                    SourceRef = entry.SourceRef.Trim(),
                    Revision = entry.Revision,
                    Answer = entry.Answer ?? "",
                    Verified = entry.Verified
                };
                return !existed;
            }
        }

        public IReadOnlyList<KnowledgeEntry> Search(string query, bool verifiedOnly)
        {
            string q = (query ?? "").Trim();
            var list = new List<KnowledgeEntry>();
            lock (gate)
            {
                foreach (KnowledgeEntry e in entries.Values)
                {
                    if (verifiedOnly && !e.Verified) continue;
                    if (String.IsNullOrEmpty(q) ||
                        e.QuestionKey.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ||
                        e.Answer.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ||
                        e.SourceRef.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        list.Add(e);
                    }
                }
            }
            return list;
        }

        public KnowledgeEntry GetLatestVerified(string questionKey)
        {
            KnowledgeEntry best = null;
            lock (gate)
            {
                foreach (KnowledgeEntry e in entries.Values)
                {
                    if (!e.Verified) continue;
                    if (!String.Equals(e.QuestionKey, questionKey, StringComparison.OrdinalIgnoreCase)) continue;
                    if (best == null || e.Revision > best.Revision) best = e;
                }
            }
            return best;
        }

        public bool HasVerifiedConflict(string questionKey)
        {
            if (String.IsNullOrWhiteSpace(questionKey)) return false;
            string firstAnswer = null;
            lock (gate)
            {
                foreach (KnowledgeEntry e in entries.Values)
                {
                    if (!e.Verified) continue;
                    if (!String.Equals(e.QuestionKey, questionKey, StringComparison.OrdinalIgnoreCase)) continue;
                    string normalized = (e.Answer ?? "").Trim().ToLowerInvariant();
                    if (firstAnswer == null)
                    {
                        firstAnswer = normalized;
                    }
                    else if (firstAnswer != normalized)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        public void ExportToFile(string filePath)
        {
            var sb = new StringBuilder();
            lock (gate)
            {
                foreach (KnowledgeEntry e in entries.Values)
                {
                    sb.AppendLine(Escape(e.QuestionKey) + "|" + Escape(e.SourceRef) + "|" + e.Revision + "|" + (e.Verified ? "1" : "0") + "|" + Escape(e.Answer));
                }
            }
            string dir = Path.GetDirectoryName(Path.GetFullPath(filePath));
            if (!String.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(filePath, sb.ToString(), new UTF8Encoding(false));
        }

        public int ImportFromFile(string filePath)
        {
            if (!File.Exists(filePath)) throw new FileNotFoundException("Knowledge file not found.", filePath);
            int added = 0;
            foreach (string line in File.ReadAllLines(filePath, Encoding.UTF8))
            {
                if (String.IsNullOrWhiteSpace(line)) continue;
                string[] p = line.Split('|');
                if (p.Length < 5) continue;
                int rev;
                if (!Int32.TryParse(p[2], out rev) || rev <= 0) continue;
                if (AddOrUpdate(new KnowledgeEntry
                {
                    QuestionKey = Unescape(p[0]),
                    SourceRef = Unescape(p[1]),
                    Revision = rev,
                    Verified = p[3] == "1",
                    Answer = Unescape(p[4])
                })) added++;
            }
            return added;
        }

        private static string Escape(string s) { return (s ?? "").Replace("\\", "\\\\").Replace("\r", "\\r").Replace("\n", "\\n").Replace("|", "\\p"); }
        private static string Unescape(string s) { return (s ?? "").Replace("\\p", "|").Replace("\\n", "\n").Replace("\\r", "\r").Replace("\\\\", "\\"); }
    }
}
