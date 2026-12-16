using RagServer.Services;
using Xunit;

namespace RagServer.Tests;

public class TextChunkerTests
{
    [Fact]
    public void ShortTextIsReturnedAsSingleChunk()
    {
        var chunks = TextChunker.Split("Короткий текст.", 1000, 150).ToList();

        Assert.Equal(["Короткий текст."], chunks);
    }

    [Fact]
    public void EmptyTextProducesNoChunks()
    {
        Assert.Empty(TextChunker.Split("   \n\n  ", 1000, 150));
    }

    [Fact]
    public void ChunksDoNotExceedRequestedSize()
    {
        var text = string.Join(" ", Enumerable.Repeat("слово", 400));

        var chunks = TextChunker.Split(text, 200, 40).ToList();

        Assert.True(chunks.Count > 1);
        Assert.All(chunks, chunk => Assert.True(chunk.Length <= 200, $"chunk of {chunk.Length} chars"));
    }

    [Fact]
    public void ChunkingKeepsEveryWordOfTheSource()
    {
        var words = Enumerable.Range(0, 200).Select(i => $"слово{i}").ToArray();

        var chunks = TextChunker.Split(string.Join(" ", words), 120, 20).ToList();
        var joined = string.Join(" ", chunks);

        Assert.All(words, word => Assert.Contains(word, joined));
    }

    [Fact]
    public void ConsecutiveChunksShareAnOverlappingFragment()
    {
        var text = string.Concat(Enumerable.Range(0, 60).Select(i => $"предложение номер {i:00}. "));

        var chunks = TextChunker.Split(text, 120, 40).ToList();

        Assert.True(chunks.Count >= 3, $"expected several chunks, got {chunks.Count}");

        for (var i = 1; i < chunks.Count; i++)
        {
            var head = chunks[i][..20];
            Assert.Contains(head, chunks[i - 1], StringComparison.Ordinal);
        }
    }

    [Fact]
    public void InvalidSizeIsRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => TextChunker.Split("текст", 0, 0).ToList());
    }
}