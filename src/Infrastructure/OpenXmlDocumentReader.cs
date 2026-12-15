using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;
using Automation.Application;
using Automation.Application.Ports;

namespace Automation.Infrastructure
{
    /// <summary>
    /// M06: Local document reader for .docx (OpenXML via ZipFile + XDocument) and UTF-8 .txt files.
    /// Enforces LocalFilePath validation before accessing any file.
    /// </summary>
    public sealed class OpenXmlDocumentReader : IDocumentReader
    {
        private static readonly XNamespace NsWord = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
        private readonly string allowedRootDirectory;

        public OpenXmlDocumentReader(string allowedRootDirectory = null)
        {
            this.allowedRootDirectory = String.IsNullOrWhiteSpace(allowedRootDirectory) ? null : allowedRootDirectory.Trim();
        }

        public Task<IReadOnlyList<PageText>> ReadTextAsync(DocumentRef document, CancellationToken ct)
        {
            if (document == null || String.IsNullOrWhiteSpace(document.FilePath))
                throw new ArgumentException("Đường dẫn tài liệu không được rỗng.", "document");

            ct.ThrowIfCancellationRequested();
            string safePath = ResolveSafePath(document.FilePath);

            return Task.Run<IReadOnlyList<PageText>>(delegate
            {
                ct.ThrowIfCancellationRequested();
                string ext = Path.GetExtension(safePath) ?? "";
                if (String.Equals(ext, ".docx", StringComparison.OrdinalIgnoreCase))
                    return ReadDocxPages(safePath, ct);

                if (String.Equals(ext, ".txt", StringComparison.OrdinalIgnoreCase))
                    return ReadTextFilePages(safePath);

                throw new NotSupportedException("Định dạng tài liệu không được hỗ trợ: " + ext);
            }, ct);
        }

        public Task<byte[]> RenderAsync(DocumentRef document, int page, CancellationToken ct)
        {
            if (document == null || String.IsNullOrWhiteSpace(document.FilePath))
                throw new ArgumentException("Đường dẫn tài liệu không được rỗng.", "document");
            if (page <= 0)
                throw new ArgumentOutOfRangeException("page", "Số trang phải lớn hơn hoặc bằng 1.");

            ct.ThrowIfCancellationRequested();
            ResolveSafePath(document.FilePath);

            throw new NotSupportedException(
                "OpenXmlDocumentReader chỉ hỗ trợ trích xuất văn bản từ .docx/.txt, không hỗ trợ kết xuất ảnh trang.");
        }

        private string ResolveSafePath(string filePath)
        {
            if (!String.IsNullOrEmpty(allowedRootDirectory))
                return LocalFilePath.EnsureWithinAllowedDirectory(filePath, allowedRootDirectory, false);

            return LocalFilePath.Validate(filePath, false);
        }

        private static IReadOnlyList<PageText> ReadTextFilePages(string filePath)
        {
            string content;
            using (var stream = File.OpenRead(filePath))
            using (var reader = new StreamReader(stream, new UTF8Encoding(false, true), true))
            {
                content = reader.ReadToEnd().TrimStart('\uFEFF');
            }

            var pages = new List<PageText>();
            pages.Add(new PageText { Page = 1, Text = content });
            return pages.AsReadOnly();
        }

        private static IReadOnlyList<PageText> ReadDocxPages(string filePath, CancellationToken ct)
        {
            using (ZipArchive archive = ZipFile.OpenRead(filePath))
            {
                ZipArchiveEntry docEntry = archive.GetEntry("word/document.xml");
                if (docEntry == null)
                    throw new InvalidDataException("Tệp DOCX không hợp lệ: thiếu mục word/document.xml.");

                XDocument xdoc;
                using (Stream entryStream = docEntry.Open())
                {
                    xdoc = XDocument.Load(entryStream);
                }

                XElement body = xdoc.Root != null ? xdoc.Root.Element(NsWord + "body") : null;
                if (body == null)
                {
                    var emptyPages = new List<PageText>();
                    emptyPages.Add(new PageText { Page = 1, Text = "" });
                    return emptyPages.AsReadOnly();
                }

                var pages = new List<PageText>();
                var currentParagraphs = new List<string>();
                int pageNumber = 1;

                foreach (XElement paragraph in body.Descendants(NsWord + "p"))
                {
                    ct.ThrowIfCancellationRequested();
                    var paragraphBuilder = new StringBuilder();

                    foreach (XElement node in paragraph.Descendants())
                    {
                        if (node.Name == NsWord + "t")
                        {
                            paragraphBuilder.Append(node.Value);
                        }
                        else if (node.Name == NsWord + "tab")
                        {
                            paragraphBuilder.Append('\t');
                        }
                        else if (node.Name == NsWord + "cr")
                        {
                            paragraphBuilder.Append(Environment.NewLine);
                        }
                        else if (node.Name == NsWord + "br")
                        {
                            XAttribute typeAttr = node.Attribute(NsWord + "type");
                            if (typeAttr != null && String.Equals(typeAttr.Value, "page", StringComparison.OrdinalIgnoreCase))
                            {
                                if (paragraphBuilder.Length > 0)
                                {
                                    currentParagraphs.Add(paragraphBuilder.ToString());
                                    paragraphBuilder.Clear();
                                }

                                pages.Add(new PageText
                                {
                                    Page = pageNumber,
                                    Text = String.Join(Environment.NewLine, currentParagraphs.ToArray())
                                });
                                pageNumber++;
                                currentParagraphs.Clear();
                            }
                            else
                            {
                                paragraphBuilder.Append(Environment.NewLine);
                            }
                        }
                    }

                    if (paragraphBuilder.Length > 0)
                        currentParagraphs.Add(paragraphBuilder.ToString());
                }

                if (currentParagraphs.Count > 0 || pages.Count == 0)
                {
                    pages.Add(new PageText
                    {
                        Page = pageNumber,
                        Text = String.Join(Environment.NewLine, currentParagraphs.ToArray())
                    });
                }

                return pages.AsReadOnly();
            }
        }
    }
}
