namespace KnowledgeHub.Domain.Documents;

public sealed record DocumentChunk(
    int Index,
    string Content,
    int CharStart,
    int CharEnd);
