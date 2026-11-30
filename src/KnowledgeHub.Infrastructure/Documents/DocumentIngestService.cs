using KnowledgeHub.Application.Abstractions.Chunking;
using KnowledgeHub.Application.Abstractions.Documents;
using KnowledgeHub.Application.Abstractions.VectorSearch;
using KnowledgeHub.Application.Common.Models;
using KnowledgeHub.Application.Documents;
using KnowledgeHub.Domain.Documents;
using Microsoft.Extensions.Options;

namespace KnowledgeHub.Infrastructure.Documents;

public sealed class DocumentIngestService : IDocumentIngestService
{
    private readonly ITextChunker _chunker;
    private readonly IEmbeddingService _embeddings;
    private readonly IVectorStore _vectorStore;
    private readonly ChunkingOptions _chunkingOptions;

    public DocumentIngestService(
        ITextChunker chunker,
        IEmbeddingService embeddings,
        IVectorStore vectorStore,
        IOptions<ChunkingOptions> chunkingOptions)
    {
        _chunker = chunker;
        _embeddings = embeddings;
        _vectorStore = vectorStore;
        _chunkingOptions = chunkingOptions.Value;
    }

    public async Task<DocumentIngestResult> IngestAsync(
        DocumentIngestRequest request,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        var chunks = _chunker.Chunk(request.Content, _chunkingOptions);
        if (chunks.Count == 0)
        {
            throw new InvalidOperationException("Document produced no chunks.");
        }

        var documentId = Guid.NewGuid().ToString();
        var ingestedAt = DateTimeOffset.UtcNow;
        var embeddings = await _embeddings.GenerateBatchAsync(
            chunks.Select(c => c.Content).ToList(),
            ct);

        var points = new List<VectorPoint>(chunks.Count);
        for (var i = 0; i < chunks.Count; i++)
        {
            var chunk = chunks[i];
            var pointId = Guid.NewGuid().ToString();

            var payload = new Dictionary<string, object>
            {
                [ChunkPayloadKeys.Content] = chunk.Content,
                [ChunkPayloadKeys.DocumentId] = documentId,
                [ChunkPayloadKeys.DocumentName] = request.DocumentName,
                [ChunkPayloadKeys.ChunkIndex] = chunk.Index,
                [ChunkPayloadKeys.CharStart] = chunk.CharStart,
                [ChunkPayloadKeys.CharEnd] = chunk.CharEnd,
                [ChunkPayloadKeys.TenantId] = request.Access.TenantId,
                [ChunkPayloadKeys.AllowedRoles] = request.Access.AllowedRoles.ToList(),
                [ChunkPayloadKeys.AllowedUserIds] = request.Access.AllowedUserIds.ToList(),
                [ChunkPayloadKeys.IngestedAt] = ingestedAt
            };

            points.Add(new VectorPoint(pointId, embeddings[i], payload));
        }

        await _vectorStore.UpsertBatchAsync(points, ct);
        return new DocumentIngestResult(documentId, points.Count);
    }
}
