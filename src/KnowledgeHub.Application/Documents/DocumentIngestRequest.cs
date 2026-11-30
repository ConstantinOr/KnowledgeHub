using KnowledgeHub.Domain.Documents;

namespace KnowledgeHub.Application.Documents;

public sealed record DocumentIngestRequest(
    string DocumentName,
    string Content,
    ChunkAccessMetadata Access);
