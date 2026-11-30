namespace KnowledgeHub.Infrastructure.Qdrant;

public sealed class QdrantOptions
{
    public const string SectionName = "Qdrant";

    public string Host { get; init; } = "localhost";
    public int Port { get; init; } = 6334;
    public bool UseTls { get; init; }
    public string? ApiKey { get; init; }

    public string CollectionName { get; init; } = "knowledge_hub";
    public ulong VectorSize { get; init; } = 768;
    public string Distance { get; init; } = "Cosine";
}
