using RagServer.Services;
using Xunit;

namespace RagServer.Tests;

public class DocumentParserTests
{
    [Fact]
    public void MarkdownChunksCarryHeadingPath()
    {
        const string markdown = """
            # Server

            Intro paragraph.

            ## Setup

            Install the packages.

            ### Database

            Point the server at PostgreSQL.

            ## Usage

            Call index_path.
            """;

        var chunks = DocumentParser.ParseMarkdown(markdown, 1000, 0);

        Assert.Equal(
            ["Server", "Server > Setup", "Server > Setup > Database", "Server > Usage"],
            chunks.Select(c => c.Heading));
    }

    [Fact]
    public void MarkdownLevelTwoHeadingResetsDeeperHeadings()
    {
        const string markdown = """
            # Top

            ## First

            ### Deep

            Text under deep.

            ## Second

            Text under second.
            """;

        var chunks = DocumentParser.ParseMarkdown(markdown, 1000, 0);

        Assert.Equal(
            [
                ("Top > First > Deep", "Text under deep."),
                ("Top > Second", "Text under second."),
            ],
            chunks.Select(c => (c.Heading ?? "", c.Content)));
    }

    [Fact]
    public void HeadingWithoutContentDoesNotProduceAChunk()
    {
        const string markdown = """
            # Only

            ## Empty section

            ## Real section

            Text.
            """;

        var chunks = DocumentParser.ParseMarkdown(markdown, 1000, 0);

        Assert.Equal([("Only > Real section", "Text.")], chunks.Select(c => (c.Heading ?? "", c.Content)));
    }

    [Fact]
    public void MarkdownListAndCodeBlocksAreKeptAsText()
    {
        const string markdown = """
            # Config

            - first item
            - second item

            ```bash
            dotnet run
            ```
            """;

        var chunk = Assert.Single(DocumentParser.ParseMarkdown(markdown, 1000, 0));

        Assert.Contains("first item", chunk.Content);
        Assert.Contains("second item", chunk.Content);
        Assert.Contains("dotnet run", chunk.Content);
    }

    [Fact]
    public void LongMarkdownSectionIsSplitIntoSeveralChunks()
    {
        var paragraph = new string('a', 400);
        var markdown = $"# Big\n\n{paragraph}\n\n{paragraph}\n\n{paragraph}\n";

        var chunks = DocumentParser.ParseMarkdown(markdown, 500, 50);

        Assert.True(chunks.Count >= 2, $"expected several chunks, got {chunks.Count}");
        Assert.All(chunks, c => Assert.Equal("Big", c.Heading));
    }

    [Fact]
    public void PdfPagesBecomePageHeadedChunks()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "architecture.pdf");

        var chunks = DocumentParser.ParsePdf(path, 1000, 0);

        Assert.Equal(["page 1", "page 2"], chunks.Select(c => c.Heading));
        Assert.Contains("pgvector", chunks[0].Content);
        Assert.Contains("SHA256", chunks[1].Content);
    }

    [Fact]
    public void DocxHeadingsAndTextAreExtracted()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "sample.docx");
        var chunks = DocumentParser.ParseDocx(path, 1000, 0);

        Assert.NotEmpty(chunks);
        // The sample has a Heading1 "Introduction" and some text
        Assert.Contains("Introduction", chunks[0].Heading ?? "");
        Assert.Contains("sample DOCX file", chunks[0].Content);
    }
}