using System.Text;
using System.Text.RegularExpressions;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Markdig;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace RagServer.Services;

/// <summary>A piece of a document that is embedded and searched as a single unit.</summary>
public sealed record DocumentChunk(string? Heading, string Content);

/// <summary>
/// Turns Markdown, PDF, Text, HTML and DOCX files into chunks. Markdown keeps its heading hierarchy,
/// PDF pages become "page N" sections. HTML uses headings.
/// </summary>
public static class DocumentParser
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder().Build();
    
    // Regex for basic HTML to text conversion
    private static readonly Regex ScriptStyleRegex = new(@"<script[^>]*>.*?</script>|<style[^>]*>.*?</style>", RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);
    private static readonly Regex TagRegex = new(@"<[^>]+>", RegexOptions.Compiled);
    private static readonly Regex WhitespaceRegex = new(@"\s+", RegexOptions.Compiled);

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

    public static IReadOnlyList<DocumentChunk> ParseHtml(string text, int chunkSize, int chunkOverlap)
    {
        // Simple HTML stripping for now. In a real scenario, use AngleSharp for proper parsing.
        var cleanText = ScriptStyleRegex.Replace(text, string.Empty);
        cleanText = TagRegex.Replace(cleanText, " ");
        cleanText = System.Net.WebUtility.HtmlDecode(cleanText);
        cleanText = WhitespaceRegex.Replace(cleanText, " ");

        return TextChunker.Split(cleanText, chunkSize, chunkOverlap)
            .Select(t => new DocumentChunk(null, t))
            .ToList();
    }

    public static IReadOnlyList<DocumentChunk> ParseText(string text, int chunkSize, int chunkOverlap)
    {
        return TextChunker.Split(text, chunkSize, chunkOverlap)
            .Select(t => new DocumentChunk(null, t))
            .ToList();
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

    public static IReadOnlyList<DocumentChunk> ParseDocx(string path, int chunkSize, int chunkOverlap)
    {
        var chunks = new List<DocumentChunk>();
        using var document = WordprocessingDocument.Open(path, false);

        var body = document.MainDocumentPart?.Document?.Body;
        if (body is null)
            return chunks;

        var currentHeading = new string?[7];
        var buffer = new StringBuilder();

        void Flush()
        {
            var text = buffer.ToString().Trim();
            buffer.Clear();
            if (text.Length == 0)
                return;

            var heading = CurrentHeading(currentHeading);
            foreach (var part in TextChunker.Split(text, chunkSize, chunkOverlap))
                chunks.Add(new DocumentChunk(heading, part));
        }

        foreach (var element in body.Elements())
        {
            switch (element)
            {
                case Paragraph para:
                {
                    var style = para.ParagraphProperties?.ParagraphStyleId?.Val?.Value;
                    var text = para.InnerText.Trim();
                    if (text.Length == 0)
                        continue;

                    // Detect heading styles (e.g., "Heading1", "Heading2")
                    if (style is not null && style.StartsWith("Heading", StringComparison.OrdinalIgnoreCase))
                    {
                        Flush();
                        if (int.TryParse(style.AsSpan(7), out var level) && level is >= 1 and <= 6)
                        {
                            currentHeading[level] = text;
                            for (var i = level + 1; i < currentHeading.Length; i++)
                                currentHeading[i] = null;
                        }
                    }
                    else
                    {
                        if (buffer.Length > 0)
                            buffer.Append("\n\n");
                        buffer.Append(text);
                    }
                    break;
                }
                case Table table:
                {
                    var tableText = table.InnerText.Trim();
                    if (tableText.Length > 0)
                    {
                        if (buffer.Length > 0)
                            buffer.Append("\n\n");
                        buffer.Append(tableText);
                    }
                    break;
                }
            }
        }

        Flush();
        return chunks;
    }

    // DOCX support requires OpenXML or Docx to Text. We'll use a placeholder or simple regex if no dependency exists.
    // For now, let's assume we might add OpenXML later or use a shell command if needed. 
    // If we don't want to add dependencies, we can skip DOCX for now or use a basic implementation.
    // Let's try to implement a basic DOCX parser using System.IO.Compression if possible, or just skip it for this sprint 
    // to avoid complexity, focusing on TXT/HTML which are easy.
    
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