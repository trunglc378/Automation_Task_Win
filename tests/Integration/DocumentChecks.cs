using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Automation.Application;
using Automation.Application.Ports;
using Automation.Domain;

// Synthetic ports exercise the service contract without PDF/OCR dependencies.
internal sealed class DocumentChecks : IDocumentReader, IOcrEngine
{
    private int calls;
    public Task<IReadOnlyList<PageText>> ReadTextAsync(DocumentRef doc, CancellationToken ct)
    {
        return Task.FromResult<IReadOnlyList<PageText>>(new[] {
            new PageText { Page = 2, Text = " " },
            new PageText { Page = 1, Text = "Hồ sơ" }
        });
    }

    public Task<byte[]> RenderAsync(DocumentRef doc, int page, CancellationToken ct)
    {
        if (page != 2) throw new Exception("Unexpected render");
        return Task.FromResult(new byte[] { 2 });
    }

    public Task<string> RecognizeAsync(byte[] image, string language, CancellationToken ct)
    {
        if (image[0] != 2 || language != "vie") throw new Exception("OCR contract");
        calls++;
        return Task.FromResult("HS-O1");
    }

    public static async Task Run()
    {
        var ports = new DocumentChecks();
        var service = new DocumentService(ports, ports);
        var spec = new ExtractionSpec {
            Language = "vie",
            ExtractFields = pages => new[] { new FieldResult {
                Key = "code", Value = pages[1].Text,
                Region = new SourceRegion { Page = 2, Width = 1, Height = 1 }
            }},
            Validate = (key, value) => value == "HS-01"
        };
        var result = await service.ExtractAsync(new DocumentRef { FilePath = "fixture" }, spec, CancellationToken.None);
        if (ports.calls != 1 || result.Pages[0].Text != "Hồ sơ" || result.Fields[0].State != FieldState.Review)
            throw new Exception("Page ordering or OCR fallback");
        Console.WriteLine("PASS synthetic OCR fallback and page order");

        bool blocked = false;
        try { service.ReadVerifiedValue("code"); }
        catch (InvalidOperationException) { blocked = true; }
        if (!blocked) throw new Exception("Unreviewed field accepted");
        Console.WriteLine("PASS review required before binding");
        result.Fields[0].Region.Page = 99;
        var accepted = await service.ReviewAsync("code", "HS-01", CancellationToken.None);
        if (accepted.Region.Page != 2 || accepted.State != FieldState.Corrected ||
            service.ReadVerifiedValue("code") != "HS-01") throw new Exception("Invalid correction");
        Console.WriteLine("PASS corrected value preserves source");
    }
}
