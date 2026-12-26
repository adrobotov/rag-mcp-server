using System.Text.Json;
using System.Text.Json.Serialization;

namespace RagServer.Benchmarks;

/// <summary>
/// Ground truth data for search quality evaluation.
/// </summary>
public class GroundTruth
{
    [JsonPropertyName("description")]
    public string Description { get; set; } = "";

    [JsonPropertyName("version")]
    public string Version { get; set; } = "";

    [JsonPropertyName("documents")]
    public Dictionary<string, string> Documents { get; set; } = new();

    [JsonPropertyName("queries")]
    public List<Query> Queries { get; set; } = new();
}

public class Query
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("language")]
    public string Language { get; set; } = "";

    [JsonPropertyName("text")]
    public string Text { get; set; } = "";

    [JsonPropertyName("expected_docs")]
    public List<string> ExpectedDocs { get; set; } = new();

    [JsonPropertyName("description")]
    public string Description { get; set; } = "";
}
