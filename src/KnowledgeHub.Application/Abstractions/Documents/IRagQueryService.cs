using KnowledgeHub.Application.Common.Models;
using KnowledgeHub.Application.Documents;

namespace KnowledgeHub.Application.Abstractions.Documents;

public interface IRagQueryService
{
    Task<IReadOnlyList<VectorSearchResult>> SearchAsync(
        RagQueryRequest request,
        CancellationToken ct);

    Task<RagQueryResult> QueryAsync(
        RagQueryRequest request,
        CancellationToken ct);
}
