using KnowledgeHub.Application.Documents;

namespace KnowledgeHub.Application.Abstractions.Documents;

public interface IDocumentIngestService
{
    Task<DocumentIngestResult> IngestAsync(
        DocumentIngestRequest request,
        CancellationToken ct);
}
