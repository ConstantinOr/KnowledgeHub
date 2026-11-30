using KnowledgeHub.Application.Common.Models;
using KnowledgeHub.Domain.Documents;

namespace KnowledgeHub.Application.Abstractions.Chunking;

public interface ITextChunker
{
    IReadOnlyList<DocumentChunk> Chunk(string text, ChunkingOptions options);
}
