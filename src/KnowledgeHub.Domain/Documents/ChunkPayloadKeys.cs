namespace KnowledgeHub.Domain.Documents;

public static class ChunkPayloadKeys
{
    public const string Content = "content";
    public const string DocumentId = "document_id";
    public const string DocumentName = "document_name";
    public const string ChunkIndex = "chunk_index";
    public const string CharStart = "char_start";
    public const string CharEnd = "char_end";
    public const string TenantId = "tenant_id";
    public const string AllowedRoles = "allowed_roles";
    public const string AllowedUserIds = "allowed_user_ids";
    public const string IngestedAt = "ingested_at";
}
