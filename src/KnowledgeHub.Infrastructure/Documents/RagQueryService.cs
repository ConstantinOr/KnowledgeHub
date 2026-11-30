using System.Text;
using KnowledgeHub.Application.Abstractions.Documents;
using KnowledgeHub.Application.Abstractions.VectorSearch;
using KnowledgeHub.Application.Common.Models;
using KnowledgeHub.Application.Documents;

namespace KnowledgeHub.Infrastructure.Documents;

public sealed class RagQueryService : IRagQueryService
{
    private const string SystemPrompt =
        """
        You are a helpful knowledge assistant. Answer the user using ONLY the provided context.
        If the context is insufficient, say you don't know. Cite document names when relevant.
        """;

    private readonly IEmbeddingService _embeddings;
    private readonly IVectorStore _vectorStore;
    private readonly IChatCompletionService _chat;

    public RagQueryService(
        IEmbeddingService embeddings,
        IVectorStore vectorStore,
        IChatCompletionService chat)
    {
        _embeddings = embeddings;
        _vectorStore = vectorStore;
        _chat = chat;
    }

    public async Task<IReadOnlyList<VectorSearchResult>> SearchAsync(
        RagQueryRequest request,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        var embedding = await _embeddings.GenerateAsync(request.Query, ct);
        var filter = new VectorSearchFilter(request.TenantId, request.UserId, request.Roles);

        return await _vectorStore.SearchAsync(embedding, request.Limit, filter, ct);
    }

    public async Task<RagQueryResult> QueryAsync(
        RagQueryRequest request,
        CancellationToken ct)
    {
        var sources = await SearchAsync(request, ct);
        if (sources.Count == 0)
        {
            return new RagQueryResult(
                "I don't know — no relevant documents were found for your access scope.",
                sources);
        }

        var contextBuilder = new StringBuilder();
        for (var i = 0; i < sources.Count; i++)
        {
            var source = sources[i];
            contextBuilder.AppendLine($"[{i + 1}] Document: {source.DocumentName} (chunk {source.ChunkIndex})");
            contextBuilder.AppendLine(source.Content);
            contextBuilder.AppendLine();
        }

        var userPrompt =
            $"""
            Context:
            {contextBuilder}

            Question: {request.Query}
            """;

        var answer = await _chat.CompleteAsync(SystemPrompt, userPrompt, ct);
        return new RagQueryResult(answer, sources);
    }
}
