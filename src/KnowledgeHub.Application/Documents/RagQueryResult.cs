using KnowledgeHub.Application.Common.Models;

namespace KnowledgeHub.Application.Documents;

public sealed record RagQueryResult(
    string Answer,
    IReadOnlyList<VectorSearchResult> Sources);
