namespace KnowledgeHub.Application.Abstractions.VectorSearch;

public interface IEmbeddingService
{
    Task<float[]> GenerateAsync(string text, CancellationToken ct);

    Task<IReadOnlyList<float[]>> GenerateBatchAsync(
        IReadOnlyList<string> texts,
        CancellationToken ct);
}
