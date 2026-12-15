using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Web.Script.Serialization;
using System.Xml.Linq;

namespace Automation.Infrastructure
{
    /// <summary>
    /// M05 (FR-08): Reads and writes tabular data in CSV, JSON, and XLSX formats (UTF-8, Vietnamese safe).
    /// </summary>
    public sealed class TabularDataAdapter
    {
        private static readonly XNamespace NsSpreadsheet = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        private static readonly XNamespace NsRel = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        private static readonly XNamespace NsPkgRel = "http://schemas.openxmlformats.org/package/2006/relationships";
        private static readonly XNamespace NsContentTypes = "http://schemas.openxmlformats.org/package/2006/content-types";
        private static readonly XNamespace NsXml = XNamespace.Xml;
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

        public IReadOnlyList<Dictionary<string, string>> ReadJson(string filePath)
        {
            string full = LocalFilePath.Validate(filePath, false);
            string json = File.ReadAllText(full, new UTF8Encoding(false, true));
            var result = new List<Dictionary<string, string>>();
            if (String.IsNullOrWhiteSpace(json)) return result;

            var serializer = new JavaScriptSerializer();
            serializer.MaxJsonLength = Int32.MaxValue;
            object parsed = serializer.DeserializeObject(json);
            var array = parsed as object[];
            if (array == null)
                throw new InvalidDataException("JSON tabular input must be an array of objects.");

            for (int i = 0; i < array.Length; i++)
            {
                var item = array[i] as IDictionary<string, object>;
                if (item == null) continue;
                var row = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (KeyValuePair<string, object> kv in item)
                {
                    if (String.IsNullOrWhiteSpace(kv.Key)) continue;
                    row[kv.Key] = kv.Value == null ? "" : Convert.ToString(kv.Value, CultureInfo.InvariantCulture);
                }
                result.Add(row);
            }
            return result;
        }

        public void WriteJson(string filePath, IReadOnlyList<IReadOnlyDictionary<string, string>> rows)
        {
            string full = LocalFilePath.Validate(filePath, true);
            var payload = new List<Dictionary<string, string>>();
            if (rows != null)
            {
                for (int i = 0; i < rows.Count; i++)
                {
                    var copy = new Dictionary<string, string>(StringComparer.Ordinal);
                    if (rows[i] != null)
                    {
                        foreach (KeyValuePair<string, string> kv in rows[i])
                            copy[kv.Key] = kv.Value ?? "";
                    }
                    payload.Add(copy);
                }
            }

            var serializer = new JavaScriptSerializer();
            serializer.MaxJsonLength = Int32.MaxValue;
            string json = serializer.Serialize(payload);

            string dir = Path.GetDirectoryName(full);
            if (!String.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            string temp = full + "." + Guid.NewGuid().ToString("N") + ".tmp";
            File.WriteAllText(temp, json, new UTF8Encoding(false));
            if (File.Exists(full)) File.Delete(full);
            File.Move(temp, full);
        }

        public void WriteXlsx(string filePath, IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyDictionary<string, string>> rows)
        {
            if (headers == null) throw new ArgumentNullException("headers");
            string full = LocalFilePath.Validate(filePath, true);
            string dir = Path.GetDirectoryName(full);
            if (!String.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            string temp = full + "." + Guid.NewGuid().ToString("N") + ".tmp";

            using (var fs = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
            using (var archive = new ZipArchive(fs, ZipArchiveMode.Create, false, Encoding.UTF8))
            {
                WriteXmlEntry(archive, "[Content_Types].xml", BuildContentTypesXml());
                WriteXmlEntry(archive, "_rels/.rels", BuildRootRelsXml());
                WriteXmlEntry(archive, "xl/workbook.xml", BuildWorkbookXml());
                WriteXmlEntry(archive, "xl/_rels/workbook.xml.rels", BuildWorkbookRelsXml());
                WriteXmlEntry(archive, "xl/worksheets/sheet1.xml", BuildSheetXml(headers, rows));
            }

            if (File.Exists(full)) File.Delete(full);
            File.Move(temp, full);
        }

        public IReadOnlyList<Dictionary<string, string>> ReadXlsx(string filePath)
        {
            string full = LocalFilePath.Validate(filePath, false);
            var result = new List<Dictionary<string, string>>();

            using (var fs = new FileStream(full, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (var archive = new ZipArchive(fs, ZipArchiveMode.Read, false, Encoding.UTF8))
            {
                List<string> sharedStrings = ReadSharedStrings(archive);
                ZipArchiveEntry sheetEntry = archive.GetEntry("xl/worksheets/sheet1.xml");
                if (sheetEntry == null)
                {
                    foreach (ZipArchiveEntry entry in archive.Entries)
                    {
                        if (entry.FullName.StartsWith("xl/worksheets/sheet", StringComparison.OrdinalIgnoreCase) &&
                            entry.FullName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
                        {
                            sheetEntry = entry;
                            break;
                        }
                    }
                }
                if (sheetEntry == null)
                    throw new InvalidDataException("XLSX file does not contain a worksheet.");

                XDocument sheetDoc;
                using (Stream s = sheetEntry.Open())
                    sheetDoc = XDocument.Load(s);

                XElement sheetData = sheetDoc.Root == null ? null : sheetDoc.Root.Element(NsSpreadsheet + "sheetData");
                if (sheetData == null) return result;

                List<string> headers = null;
                foreach (XElement rowEl in sheetData.Elements(NsSpreadsheet + "row"))
                {
                    var cellMap = new SortedDictionary<int, string>();
                    int fallbackCol = 0;
                    foreach (XElement cEl in rowEl.Elements(NsSpreadsheet + "c"))
                    {
                        XAttribute refAttr = cEl.Attribute("r");
                        int colIdx = refAttr != null ? ParseColumnIndex(refAttr.Value) : fallbackCol;
                        if (colIdx < 0) colIdx = fallbackCol;
                        fallbackCol = colIdx + 1;
                        cellMap[colIdx] = ReadCellValue(cEl, sharedStrings);
                    }

                    if (headers == null)
                    {
                        headers = new List<string>();
                        int maxCol = -1;
                        foreach (int col in cellMap.Keys)
                            if (col > maxCol) maxCol = col;
                        for (int c = 0; c <= maxCol; c++)
                        {
                            string h;
                            headers.Add(cellMap.TryGetValue(c, out h) ? h.Trim() : "");
                        }
                    }
                    else
                    {
                        var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                        bool hasAny = false;
                        for (int c = 0; c < headers.Count; c++)
                        {
                            string key = headers[c];
                            if (String.IsNullOrEmpty(key)) continue;
                            string val;
                            if (!cellMap.TryGetValue(c, out val)) val = "";
                            if (val.Length > 0) hasAny = true;
                            dict[key] = val;
                        }
                        if (hasAny || dict.Count > 0)
                            result.Add(dict);
                    }
                }
            }

            return result;
        }

        private static void WriteXmlEntry(ZipArchive archive, string entryPath, XDocument doc)
        {
            ZipArchiveEntry entry = archive.CreateEntry(entryPath, CompressionLevel.Optimal);
            using (Stream stream = entry.Open())
            using (var writer = new StreamWriter(stream, new UTF8Encoding(false)))
            {
                doc.Save(writer);
            }
        }

        private static XDocument BuildContentTypesXml()
        {
            return new XDocument(
                new XDeclaration("1.0", "UTF-8", "yes"),
                new XElement(NsContentTypes + "Types",
                    new XElement(NsContentTypes + "Default",
                        new XAttribute("Extension", "rels"),
                        new XAttribute("ContentType", "application/vnd.openxmlformats-package.relationships+xml")),
                    new XElement(NsContentTypes + "Default",
                        new XAttribute("Extension", "xml"),
                        new XAttribute("ContentType", "application/xml")),
                    new XElement(NsContentTypes + "Override",
                        new XAttribute("PartName", "/xl/workbook.xml"),
                        new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml")),
                    new XElement(NsContentTypes + "Override",
                        new XAttribute("PartName", "/xl/worksheets/sheet1.xml"),
                        new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"))
                )
            );
        }

        private static XDocument BuildRootRelsXml()
        {
            return new XDocument(
                new XDeclaration("1.0", "UTF-8", "yes"),
                new XElement(NsPkgRel + "Relationships",
                    new XElement(NsPkgRel + "Relationship",
                        new XAttribute("Id", "rId1"),
                        new XAttribute("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument"),
                        new XAttribute("Target", "xl/workbook.xml"))
                )
            );
        }

        private static XDocument BuildWorkbookXml()
        {
            return new XDocument(
                new XDeclaration("1.0", "UTF-8", "yes"),
                new XElement(NsSpreadsheet + "workbook",
                    new XAttribute(XNamespace.Xmlns + "r", NsRel.NamespaceName),
                    new XElement(NsSpreadsheet + "sheets",
                        new XElement(NsSpreadsheet + "sheet",
                            new XAttribute("name", "Sheet1"),
                            new XAttribute("sheetId", "1"),
                            new XAttribute(NsRel + "id", "rId1"))
                    )
                )
            );
        }

        private static XDocument BuildWorkbookRelsXml()
        {
            return new XDocument(
                new XDeclaration("1.0", "UTF-8", "yes"),
                new XElement(NsPkgRel + "Relationships",
                    new XElement(NsPkgRel + "Relationship",
                        new XAttribute("Id", "rId1"),
                        new XAttribute("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet"),
                        new XAttribute("Target", "worksheets/sheet1.xml"))
                )
            );
        }

        private static XDocument BuildSheetXml(IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyDictionary<string, string>> rows)
        {
            var sheetData = new XElement(NsSpreadsheet + "sheetData");

            var headerRow = new XElement(NsSpreadsheet + "row", new XAttribute("r", "1"));
            for (int c = 0; c < headers.Count; c++)
            {
                headerRow.Add(BuildInlineStringCell(c, 1, headers[c] ?? ""));
            }
            sheetData.Add(headerRow);

            if (rows != null)
            {
                for (int r = 0; r < rows.Count; r++)
                {
                    int excelRow = r + 2;
                    var rowEl = new XElement(NsSpreadsheet + "row",
                        new XAttribute("r", excelRow.ToString(CultureInfo.InvariantCulture)));
                    IReadOnlyDictionary<string, string> row = rows[r];
                    for (int c = 0; c < headers.Count; c++)
                    {
                        string val = "";
                        if (row != null)
                        {
                            string found;
                            if (row.TryGetValue(headers[c], out found) && found != null)
                                val = found;
                        }
                        rowEl.Add(BuildInlineStringCell(c, excelRow, val));
                    }
                    sheetData.Add(rowEl);
                }
            }

            return new XDocument(
                new XDeclaration("1.0", "UTF-8", "yes"),
                new XElement(NsSpreadsheet + "worksheet", sheetData)
            );
        }

        private static XElement BuildInlineStringCell(int colIndex, int rowNumber, string text)
        {
            string cellRef = ToColumnName(colIndex) + rowNumber.ToString(CultureInfo.InvariantCulture);
            return new XElement(NsSpreadsheet + "c",
                new XAttribute("r", cellRef),
                new XAttribute("t", "inlineStr"),
                new XElement(NsSpreadsheet + "is",
                    new XElement(NsSpreadsheet + "t",
                        new XAttribute(NsXml + "space", "preserve"),
                        text ?? "")
                )
            );
        }

        private static string ToColumnName(int zeroBasedIndex)
        {
            int n = zeroBasedIndex;
            var sb = new StringBuilder();
            while (n >= 0)
            {
                sb.Insert(0, (char)('A' + (n % 26)));
                n = (n / 26) - 1;
            }
            return sb.ToString();
        }

        private static int ParseColumnIndex(string cellRef)
        {
            if (String.IsNullOrEmpty(cellRef)) return -1;
            int col = 0;
            bool foundLetter = false;
            for (int i = 0; i < cellRef.Length; i++)
            {
                char ch = cellRef[i];
                if (ch >= 'A' && ch <= 'Z')
                {
                    col = col * 26 + (ch - 'A' + 1);
                    foundLetter = true;
                }
                else if (ch >= 'a' && ch <= 'z')
                {
                    col = col * 26 + (ch - 'a' + 1);
                    foundLetter = true;
                }
                else
                {
                    break;
                }
            }
            return foundLetter ? (col - 1) : -1;
        }

        private static List<string> ReadSharedStrings(ZipArchive archive)
        {
            var list = new List<string>();
            ZipArchiveEntry entry = archive.GetEntry("xl/sharedStrings.xml");
            if (entry == null) return list;
            using (Stream s = entry.Open())
            {
                XDocument doc = XDocument.Load(s);
                if (doc.Root == null) return list;
                foreach (XElement si in doc.Root.Elements(NsSpreadsheet + "si"))
                {
                    var sb = new StringBuilder();
                    foreach (XElement t in si.Descendants(NsSpreadsheet + "t"))
                        sb.Append(t.Value);
                    list.Add(sb.ToString());
                }
            }
            return list;
        }

        private static string ReadCellValue(XElement cEl, List<string> sharedStrings)
        {
            XAttribute typeAttr = cEl.Attribute("t");
            string type = typeAttr != null ? typeAttr.Value : "";
            if (String.Equals(type, "inlineStr", StringComparison.Ordinal))
            {
                XElement isEl = cEl.Element(NsSpreadsheet + "is");
                if (isEl == null) return "";
                var sb = new StringBuilder();
                foreach (XElement t in isEl.Descendants(NsSpreadsheet + "t"))
                    sb.Append(t.Value);
                return sb.ToString();
            }
            XElement vEl = cEl.Element(NsSpreadsheet + "v");
            if (vEl == null) return "";
            if (String.Equals(type, "s", StringComparison.Ordinal))
            {
                int idx;
                if (Int32.TryParse(vEl.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out idx) &&
                    idx >= 0 && idx < sharedStrings.Count)
                    return sharedStrings[idx];
                return "";
            }
            return vEl.Value ?? "";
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
