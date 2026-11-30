using KnowledgeHub.Application.Common.Models;
using KnowledgeHub.Infrastructure.Chunking;

namespace KnowledgeHub.Infrastructure.Tests.Chunking;

public sealed class OverlappingTextChunkerTests
{
    private readonly OverlappingTextChunker _sut = new();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Chunk_EmptyOrWhitespace_ReturnsEmpty(string? text)
    {
        var result = _sut.Chunk(text!, new ChunkingOptions { ChunkSize = 10, Overlap = 2 });
        Assert.Empty(result);
    }

    [Fact]
    public void Chunk_ShorterThanChunkSize_ReturnsSingleChunkWithOffsets()
    {
        const string text = "hello";
        var result = _sut.Chunk(text, new ChunkingOptions { ChunkSize = 10, Overlap = 2 });

        var chunk = Assert.Single(result);
        Assert.Equal(0, chunk.Index);
        Assert.Equal(text, chunk.Content);
        Assert.Equal(0, chunk.CharStart);
        Assert.Equal(text.Length, chunk.CharEnd);
    }

    [Fact]
    public void Chunk_WithOverlap_ProducesOverlappingWindows()
    {
        // chunkSize=10, overlap=3 => step=7; text length 25 => starts 0,7,14,21
        var text = new string('a', 25);
        var result = _sut.Chunk(text, new ChunkingOptions { ChunkSize = 10, Overlap = 3 });

        Assert.Equal(4, result.Count);
        Assert.Equal([0, 1, 2, 3], result.Select(c => c.Index).ToArray());

        Assert.Equal(0, result[0].CharStart);
        Assert.Equal(10, result[0].CharEnd);
        Assert.Equal(7, result[1].CharStart);
        Assert.Equal(17, result[1].CharEnd);
        Assert.Equal(14, result[2].CharStart);
        Assert.Equal(24, result[2].CharEnd);
        Assert.Equal(21, result[3].CharStart);
        Assert.Equal(25, result[3].CharEnd);

        Assert.Equal(3, result[0].CharEnd - result[1].CharStart); // overlap chars
        Assert.Equal(10, result[0].Content.Length);
        Assert.Equal(4, result[3].Content.Length);
    }

    [Fact]
    public void Chunk_InvalidChunkSize_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _sut.Chunk("abc", new ChunkingOptions { ChunkSize = 0, Overlap = 0 }));
    }

    [Fact]
    public void Chunk_OverlapNotLessThanChunkSize_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _sut.Chunk("abc", new ChunkingOptions { ChunkSize = 5, Overlap = 5 }));
    }
}
