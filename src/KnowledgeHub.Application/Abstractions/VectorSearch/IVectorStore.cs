using KnowledgeHub.Application.Common.Models;

namespace KnowledgeHub.Application.Abstractions.VectorSearch;

public interface IVectorStore
{
    Task CreateCollectionIfNotExistsAsync(CancellationToken ct);

    Task UpsertAsync(
        string id,
        float[] embedding,
        Dictionary<string, object> payload,
        CancellationToken ct);

    Task UpsertBatchAsync(
        IReadOnlyList<VectorPoint> points,
        CancellationToken ct);

    Task<IReadOnlyList<VectorSearchResult>> SearchAsync(
        float[] embedding,
        int limit,
        VectorSearchFilter? filter,
        CancellationToken ct);
}
