using System.Text;
using KnowledgeHub.Application.Abstractions.Documents;
using UglyToad.PdfPig;

namespace KnowledgeHub.Infrastructure.Parsing;

public sealed class PdfDocumentExtractor : IDocumentTextExtractor
{
    public bool CanExtract(string fileName, string? contentType)
    {
        var ext = Path.GetExtension(fileName);
        return ext.Equals(".pdf", StringComparison.OrdinalIgnoreCase)
            || contentType is "application/pdf";
    }

    public async Task<string> ExtractAsync(Stream content, string fileName, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        // PdfPig needs a seekable stream; multipart uploads often aren't.
        await using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, ct);
        buffer.Position = 0;

        using var document = PdfDocument.Open(buffer);
        var sb = new StringBuilder();

        foreach (var page in document.GetPages())
        {
            ct.ThrowIfCancellationRequested();
            var text = page.Text;
            if (string.IsNullOrWhiteSpace(text))
            {
                continue;
            }

            if (sb.Length > 0)
            {
                sb.AppendLine().AppendLine();
            }

            sb.Append(text.Trim());
        }

        var extracted = sb.ToString().Trim();
        if (string.IsNullOrWhiteSpace(extracted))
        {
            throw new InvalidOperationException(
                "No extractable text found in PDF (scanned/image-only PDFs are not supported).");
        }

        return extracted;
    }
}
