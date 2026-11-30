using KnowledgeHub.Application.Abstractions.Documents;

namespace KnowledgeHub.Infrastructure.Parsing;

public sealed class DocumentTextExtractor : IDocumentTextExtractor
{
    private readonly IReadOnlyList<IDocumentTextExtractor> _extractors;

    public DocumentTextExtractor(IEnumerable<IDocumentTextExtractor> extractors)
    {
        _extractors = extractors.ToList();
    }

    public bool CanExtract(string fileName, string? contentType) =>
        _extractors.Any(e => e.CanExtract(fileName, contentType));

    public Task<string> ExtractAsync(Stream content, string fileName, CancellationToken ct)
    {
        var extractor = _extractors.FirstOrDefault(e => e.CanExtract(fileName, null))
            ?? throw new NotSupportedException($"Unsupported file type: {fileName}");

        return extractor.ExtractAsync(content, fileName, ct);
    }
}
