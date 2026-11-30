namespace KnowledgeHub.Application.Common.Models;

public sealed record VectorSearchResult(
    string Id,
    float Score,
    string Content,
    string DocumentId,
    string DocumentName,
    int ChunkIndex,
    int CharStart,
    int CharEnd,
    string TenantId,
    IReadOnlyList<string> AllowedRoles,
    IReadOnlyList<string> AllowedUserIds);
