using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Automation.Application.Ports;
using Automation.Domain;

namespace Automation.Application
{
    public sealed class DocumentRef
    {
        public string FilePath { get; set; }
    }

    public sealed class PageText
    {
        public int Page { get; set; }
        public string Text { get; set; }
    }

    public sealed class SourceRegion
    {
        public int Page { get; set; }
        public double X { get; set; }
        public double Y { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }
    }

    public sealed class ExtractionSpec
    {
        public string Language { get; set; }
        public Func<IReadOnlyList<PageText>, IEnumerable<FieldResult>> ExtractFields { get; set; }
        public Func<string, string, bool> Validate { get; set; }
    }

    public sealed class ExtractionResult
    {
        public IReadOnlyList<PageText> Pages { get; set; }
        public IReadOnlyList<FieldResult> Fields { get; set; }
    }

    public sealed class FieldResult
    {
        public string Key { get; set; }
        public string Value { get; set; }
        public SourceRegion Region { get; set; }
        public FieldState State { get; set; }
    }

    public sealed class DocumentService
    {
        private sealed class ReviewField
        {
            public FieldResult Field;
            public Func<string, string, bool> Validate;
        }

        private readonly IDocumentReader reader;
        private readonly IOcrEngine engine;
        private readonly Dictionary<string, ReviewField> fields = new Dictionary<string, ReviewField>();

        public DocumentService(IDocumentReader reader, IOcrEngine engine)
        {
            if (reader == null) throw new ArgumentNullException("reader");
            if (engine == null) throw new ArgumentNullException("engine");
            this.reader = reader;
            this.engine = engine;
        }

        public async Task<ExtractionResult> ExtractAsync(DocumentRef documentRef, ExtractionSpec extractionSpec, CancellationToken ct)
        {
            if (extractionSpec == null || extractionSpec.ExtractFields == null || extractionSpec.Validate == null)
                throw new ArgumentException("Extraction requires a field mapper and validation rules.");
            var indexed = new List<PageText>(await reader.ReadTextAsync(documentRef, ct).ConfigureAwait(false));
            indexed.Sort(delegate(PageText first, PageText second) { return first.Page.CompareTo(second.Page); });

            var pages = new List<PageText>();
            foreach (var entry in indexed)
            {
                ct.ThrowIfCancellationRequested();
                var value = entry.Text;
                if (String.IsNullOrWhiteSpace(value))
                {
                    var image = await reader.RenderAsync(documentRef, entry.Page, ct).ConfigureAwait(false);
                    value = await engine.RecognizeAsync(image, extractionSpec.Language, ct).ConfigureAwait(false);
                }

                pages.Add(new PageText { Page = entry.Page, Text = value });
            }

            var output = new List<FieldResult>();
            var batch = new Dictionary<string, ReviewField>();
            foreach (var item in extractionSpec.ExtractFields(pages.AsReadOnly()))
            {
                ct.ThrowIfCancellationRequested();
                var field = Copy(item);
                field.State = extractionSpec.Validate(field.Key, field.Value) ? FieldState.Valid : FieldState.Review;
                batch.Add(field.Key, new ReviewField { Field = field, Validate = extractionSpec.Validate });
                output.Add(Copy(field));
            }

            lock (fields)
            {
                ct.ThrowIfCancellationRequested();
                foreach (var key in batch.Keys)
                    if (fields.ContainsKey(key)) throw new InvalidOperationException("Field keys must be unique in a review session.");
                foreach (var entry in batch) fields.Add(entry.Key, entry.Value);
            }
            return new ExtractionResult { Pages = pages.AsReadOnly(), Fields = output.AsReadOnly() };
        }

        public Task<FieldResult> ReviewAsync(string fieldKey, string correctedValue, CancellationToken ct)
        {
            lock (fields)
            {
                ct.ThrowIfCancellationRequested();
                var entry = fields[fieldKey];
                if (!entry.Validate(fieldKey, correctedValue))
                    throw new ArgumentException("The corrected value does not satisfy the field rule.", "correctedValue");
                entry.Field.Value = correctedValue;
                entry.Field.State = FieldState.Corrected;
                return Task.FromResult(Copy(entry.Field));
            }
        }

        public string ReadVerifiedValue(string fieldKey)
        {
            lock (fields)
            {
                var field = fields[fieldKey].Field;
                if (field.State == FieldState.Review) throw new InvalidOperationException("The field requires review.");
                return field.Value;
            }
        }

        private static FieldResult Copy(FieldResult field)
        {
            var source = field.Region;
            return new FieldResult
            {
                Key = field.Key, Value = field.Value, State = field.State,
                Region = source == null ? null : new SourceRegion
                {
                    Page = source.Page, X = source.X, Y = source.Y, Width = source.Width, Height = source.Height
                }
            };
        }
    }
}
