using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Automation.Infrastructure
{
    /// <summary>
    /// M05 (FR-08): Reads and writes tabular data in CSV and JSON formats (UTF-8, Vietnamese safe).
    /// </summary>
    public sealed class TabularDataAdapter
    {
        public IReadOnlyList<Dictionary<string, string>> ReadCsv(string filePath)
        {
            string full = LocalFilePath.Validate(filePath, false);
            string text = File.ReadAllText(full, new UTF8Encoding(false, true));
            var rows = ParseCsvRows(text);
            var result = new List<Dictionary<string, string>>();
            if (rows.Count == 0) return result;

            List<string> headers = rows[0];
            for (int r = 1; r < rows.Count; r++)
            {
                var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                List<string> row = rows[r];
                for (int c = 0; c < headers.Count; c++)
                {
                    string key = headers[c].Trim();
                    if (String.IsNullOrEmpty(key)) continue;
                    dict[key] = c < row.Count ? row[c] : "";
                }
                result.Add(dict);
            }
            return result;
        }

        public void WriteCsv(string filePath, IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyDictionary<string, string>> rows)
        {
            string full = LocalFilePath.Validate(filePath, true);
            var sb = new StringBuilder();
            for (int i = 0; i < headers.Count; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append(EscapeCsv(headers[i]));
            }
            sb.AppendLine();

            foreach (IReadOnlyDictionary<string, string> row in rows)
            {
                for (int i = 0; i < headers.Count; i++)
                {
                    if (i > 0) sb.Append(',');
                    string val;
                    if (!row.TryGetValue(headers[i], out val)) val = "";
                    sb.Append(EscapeCsv(val));
                }
                sb.AppendLine();
            }

            string dir = Path.GetDirectoryName(full);
            if (!String.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            string temp = full + "." + Guid.NewGuid().ToString("N") + ".tmp";
            File.WriteAllText(temp, sb.ToString(), new UTF8Encoding(true));
            if (File.Exists(full)) File.Delete(full);
            File.Move(temp, full);
        }

        private static string EscapeCsv(string value)
        {
            string v = value ?? "";
            if (v.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0)
                return "\"" + v.Replace("\"", "\"\"") + "\"";
            return v;
        }

        private static List<List<string>> ParseCsvRows(string text)
        {
            var rows = new List<List<string>>();
            var currentRow = new List<string>();
            var field = new StringBuilder();
            bool inQuotes = false;

            for (int i = 0; i < text.Length; i++)
            {
                char ch = text[i];
                if (inQuotes)
                {
                    if (ch == '"')
                    {
                        if (i + 1 < text.Length && text[i + 1] == '"')
                        {
                            field.Append('"');
                            i++;
                        }
                        else
                        {
                            inQuotes = false;
                        }
                    }
                    else
                    {
                        field.Append(ch);
                    }
                }
                else
                {
                    if (ch == '"')
                    {
                        inQuotes = true;
                    }
                    else if (ch == ',')
                    {
                        currentRow.Add(field.ToString());
                        field.Clear();
                    }
                    else if (ch == '\r' || ch == '\n')
                    {
                        if (ch == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
                        currentRow.Add(field.ToString());
                        field.Clear();
                        if (currentRow.Count > 1 || (currentRow.Count == 1 && currentRow[0].Length > 0))
                            rows.Add(currentRow);
                        currentRow = new List<string>();
                    }
                    else
                    {
                        field.Append(ch);
                    }
                }
            }

            if (field.Length > 0 || currentRow.Count > 0)
            {
                currentRow.Add(field.ToString());
                rows.Add(currentRow);
            }
            return rows;
        }
    }
}
