using KnowledgeHub.Application.Abstractions.Chunking;
using KnowledgeHub.Application.Common.Models;
using KnowledgeHub.Domain.Documents;

namespace KnowledgeHub.Infrastructure.Chunking;

public sealed class OverlappingTextChunker : ITextChunker
{
    public IReadOnlyList<DocumentChunk> Chunk(string text, ChunkingOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (string.IsNullOrWhiteSpace(text))
        {
            return [];
        }

        if (options.ChunkSize <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "ChunkSize must be > 0.");
        }

        if (options.Overlap < 0 || options.Overlap >= options.ChunkSize)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "Overlap must be >= 0 and < ChunkSize.");
        }

        var step = options.ChunkSize - options.Overlap;
        var chunks = new List<DocumentChunk>();
        var index = 0;

        for (var start = 0; start < text.Length; start += step)
        {
            var length = Math.Min(options.ChunkSize, text.Length - start);
            var content = text.Substring(start, length);
            chunks.Add(new DocumentChunk(index++, content, start, start + length));

            if (start + length >= text.Length)
            {
                break;
            }
        }

        return chunks;
    }
}
