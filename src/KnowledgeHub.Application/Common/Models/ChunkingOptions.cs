namespace KnowledgeHub.Application.Common.Models;

public sealed class ChunkingOptions
{
    public const string SectionName = "Chunking";

    public int ChunkSize { get; init; } = 1000;
    public int Overlap { get; init; } = 200;
}
