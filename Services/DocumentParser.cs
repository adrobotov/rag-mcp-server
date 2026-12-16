using System.Text;
using Markdig;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace RagServer.Services;

/// <summary>A piece of a document that is embedded and searched as a single unit.</summary>
public sealed record DocumentChunk(string? Heading, string Content);

/// <summary>
/// Turns Markdown and PDF files into chunks. Markdown keeps its heading hierarchy,
/// PDF pages become "page N" sections.
/// </summary>
public static class DocumentParser
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder().Build();

    public static IReadOnlyList<DocumentChunk> ParseMarkdown(string text, int chunkSize, int chunkOverlap)
    {
        var document = Markdown.Parse(text, Pipeline);
        var chunks = new List<DocumentChunk>();
        var headings = new string?[7];
        var buffer = new StringBuilder();

        void Flush()
        {
            var body = buffer.ToString().Trim();
            buffer.Clear();
            if (body.Length == 0)
                return;

            var heading = CurrentHeading(headings);
            foreach (var part in TextChunker.Split(body, chunkSize, chunkOverlap))
                chunks.Add(new DocumentChunk(heading, part));
        }

        void Walk(Block block)
        {
            switch (block)
            {
                case HeadingBlock heading:
                    Flush();
                    var level = Math.Clamp(heading.Level, 1, 6);
                    headings[level] = PlainText(heading.Inline);
                    for (var i = level + 1; i < headings.Length; i++)
                        headings[i] = null;
                    return;

                case LeafBlock leaf:
                    var leafText = PlainText(leaf.Inline);
                    if (leafText.Length == 0)
                        leafText = leaf.Lines.ToString();
                    if (leafText.Length > 0)
                    {
                        if (buffer.Length > 0)
                            buffer.Append("\n\n");
                        buffer.Append(leafText.Trim());
                    }
                    return;

                case ContainerBlock container:
                    foreach (var child in container)
                        Walk(child);
                    return;
            }
        }

        foreach (var block in document)
            Walk(block);

        Flush();
        return chunks;
    }

    public static IReadOnlyList<DocumentChunk> ParsePdf(string path, int chunkSize, int chunkOverlap)
    {
        var chunks = new List<DocumentChunk>();
        using var document = PdfDocument.Open(path);

        var pageNumber = 0;
        foreach (var page in document.GetPages())
        {
            pageNumber++;
            var text = ContentOrderTextExtractor.GetText(page);
            if (string.IsNullOrWhiteSpace(text))
                continue;

            var heading = $"page {pageNumber}";
            foreach (var part in TextChunker.Split(text.Trim(), chunkSize, chunkOverlap))
                chunks.Add(new DocumentChunk(heading, part));
        }

        return chunks;
    }

    private static string? CurrentHeading(string?[] headings)
    {
        var parts = headings.Skip(1).Where(h => !string.IsNullOrWhiteSpace(h)).ToArray();
        return parts.Length == 0 ? null : string.Join(" > ", parts);
    }

    private static string PlainText(ContainerInline? container)
    {
        if (container is null)
            return string.Empty;

        var builder = new StringBuilder();
        AppendInline(container, builder);
        return builder.ToString().Trim();
    }

    private static void AppendInline(ContainerInline container, StringBuilder builder)
    {
        foreach (var inline in container)
        {
            switch (inline)
            {
                case LiteralInline literal:
                    builder.Append(literal.Content.ToString());
                    break;
                case CodeInline code:
                    builder.Append(code.Content);
                    break;
                case LineBreakInline:
                    builder.Append('\n');
                    break;
                case ContainerInline nested:
                    AppendInline(nested, builder);
                    break;
            }
        }
    }
}