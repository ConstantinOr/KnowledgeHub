namespace KnowledgeHub.Application.Common.Models;

public sealed record VectorSearchFilter(
    string TenantId,
    string? UserId = null,
    IReadOnlyList<string>? Roles = null);
