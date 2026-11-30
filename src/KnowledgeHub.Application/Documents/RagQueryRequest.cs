namespace KnowledgeHub.Application.Documents;

public sealed record RagQueryRequest(
    string Query,
    string TenantId,
    string? UserId = null,
    IReadOnlyList<string>? Roles = null,
    int Limit = 5);
