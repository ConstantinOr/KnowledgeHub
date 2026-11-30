namespace KnowledgeHub.Domain.Documents;

public sealed record ChunkAccessMetadata(
    string TenantId,
    IReadOnlyList<string> AllowedRoles,
    IReadOnlyList<string> AllowedUserIds);
