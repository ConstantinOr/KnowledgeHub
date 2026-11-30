using KnowledgeHub.Application.Abstractions.Documents;

namespace KnowledgeHub.Infrastructure.Parsing;

public sealed class PlainTextDocumentExtractor : IDocumentTextExtractor
{
    private static readonly HashSet<string> Extensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".txt",
        ".md"
    };

    public bool CanExtract(string fileName, string? contentType)
    {
        var ext = Path.GetExtension(fileName);
        if (Extensions.Contains(ext))
        {
            return true;
        }

        return contentType is "text/plain" or "text/markdown" or "text/x-markdown";
    }

    public async Task<string> ExtractAsync(Stream content, string fileName, CancellationToken ct)
    {
        using var reader = new StreamReader(content, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
        return await reader.ReadToEndAsync(ct);
    }
}
