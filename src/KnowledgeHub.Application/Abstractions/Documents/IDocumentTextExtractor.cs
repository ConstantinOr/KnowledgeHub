namespace KnowledgeHub.Application.Abstractions.Documents;

public interface IDocumentTextExtractor
{
    bool CanExtract(string fileName, string? contentType);

    Task<string> ExtractAsync(Stream content, string fileName, CancellationToken ct);
}
