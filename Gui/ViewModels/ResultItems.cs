using RagServer.Client;

namespace RagServer.Gui.ViewModels;

/// <summary>
/// View model for a search result item.
/// </summary>
public sealed class SearchResultItem
{
    public string Path { get; }
    public string? Heading { get; }
    public string Content { get; }
    public double Score { get; }

    public string ScoreText => $"{Score:F4}";

    public string DisplayText
    {
        get
        {
            var heading = string.IsNullOrWhiteSpace(Heading) ? "(no heading)" : Heading;
            return $"{ScoreText} | {heading}";
        }
    }

    public SearchResultItem(SearchResult result)
    {
        Path = result.Path;
        Heading = result.Heading;
        Content = result.Content;
        Score = result.Score;
    }
}

/// <summary>
/// View model for an indexed document.
/// </summary>
public sealed class DocumentItem
{
    public string Path { get; }
    public string DocType { get; }
    public int Chunks { get; }
    public DateTime IndexedAt { get; }

    public string IndexedAtText => IndexedAt.ToString("yyyy-MM-dd HH:mm:ss");

    public string DisplayText => $"{Path} ({DocType}, {Chunks} chunks)";

    public DocumentItem(DocumentInfo info)
    {
        Path = info.Path;
        DocType = info.DocType;
        Chunks = info.Chunks;
        IndexedAt = info.IndexedAt;
    }
}
