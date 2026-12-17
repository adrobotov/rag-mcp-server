using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace RagServer.Client
{
    /// <summary>
    /// Client for interacting with RAG MCP Server Web API
    /// </summary>
    public class RagClient : IDisposable
    {
        private readonly HttpClient _httpClient;
        private readonly JsonSerializerOptions _jsonOptions;
        private bool _disposed = false;

        /// <summary>
        /// Create a new RAG client
        /// </summary>
        /// <param name="baseUrl">Base URL of the RAG server (e.g., "http://localhost:5000")</param>
        public RagClient(string baseUrl)
        {
            if (string.IsNullOrWhiteSpace(baseUrl))
                throw new ArgumentException("Base URL cannot be empty", nameof(baseUrl));

            _httpClient = new HttpClient
            {
                BaseAddress = new Uri(baseUrl),
                Timeout = TimeSpan.FromSeconds(30)
            };

            _jsonOptions = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                WriteIndented = false
            };
        }

        /// <summary>
        /// Search the knowledge base
        /// </summary>
        public async Task<SearchResponse> SearchAsync(
            string query, 
            int limit = 10,
            string? tag = null,
            string? pathPrefix = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(query))
                throw new ArgumentException("Query cannot be empty", nameof(query));

            var queryParams = new List<string>
            {
                $"query={Uri.EscapeDataString(query)}",
                $"limit={limit}"
            };

            if (!string.IsNullOrWhiteSpace(tag))
                queryParams.Add($"tag={Uri.EscapeDataString(tag)}");

            if (!string.IsNullOrWhiteSpace(pathPrefix))
                queryParams.Add($"pathPrefix={Uri.EscapeDataString(pathPrefix)}");

            var url = $"/api/search?{string.Join("&", queryParams)}";
            
            using var response = await _httpClient.GetAsync(url, cancellationToken);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<SearchResponse>(json, _jsonOptions);

            return result ?? throw new InvalidOperationException("Failed to deserialize search response");
        }

        /// <summary>
        /// List all indexed documents
        /// </summary>
        public async Task<ListDocumentsResponse> ListDocumentsAsync(CancellationToken cancellationToken = default)
        {
            using var response = await _httpClient.GetAsync("/api/search/documents", cancellationToken);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<ListDocumentsResponse>(json, _jsonOptions);

            return result ?? throw new InvalidOperationException("Failed to deserialize list documents response");
        }

        /// <summary>
        /// Delete a document
        /// </summary>
        public async Task<DeleteDocumentResponse> DeleteDocumentAsync(string path, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("Path cannot be empty", nameof(path));

            var url = $"/api/search/documents?path={Uri.EscapeDataString(path)}";
            
            using var response = await _httpClient.DeleteAsync(url, cancellationToken);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<DeleteDocumentResponse>(json, _jsonOptions);

            return result ?? throw new InvalidOperationException("Failed to deserialize delete document response");
        }

        /// <summary>
        /// Prune missing documents
        /// </summary>
        public async Task<PruneResponse> PruneMissingAsync(CancellationToken cancellationToken = default)
        {
            using var response = await _httpClient.PostAsync("/api/search/prune", null, cancellationToken);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<PruneResponse>(json, _jsonOptions);

            return result ?? throw new InvalidOperationException("Failed to deserialize prune response");
        }

        /// <summary>
        /// Index a file or directory
        /// </summary>
        public async Task<IndexResponse> IndexAsync(string path, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("Path cannot be empty", nameof(path));

            var url = $"/api/index?path={Uri.EscapeDataString(path)}";
            
            using var response = await _httpClient.PostAsync(url, null, cancellationToken);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<IndexResponse>(json, _jsonOptions);

            return result ?? throw new InvalidOperationException("Failed to deserialize index response");
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                _httpClient.Dispose();
                _disposed = true;
            }
        }
    }

    #region Response Models

    public class SearchResponse
    {
        public string Query { get; set; } = string.Empty;
        public int Count { get; set; }
        public List<SearchResult> Results { get; set; } = new();
    }

    public class SearchResult
    {
        public string Path { get; set; } = string.Empty;
        public string? Heading { get; set; }
        public string Content { get; set; } = string.Empty;
        public double Score { get; set; }
    }

    public class ListDocumentsResponse
    {
        public int Count { get; set; }
        public List<DocumentInfo> Documents { get; set; } = new();
    }

    public class DocumentInfo
    {
        public string Path { get; set; } = string.Empty;
        public string DocType { get; set; } = string.Empty;
        public int Chunks { get; set; }
        public DateTime IndexedAt { get; set; }
    }

    public class DeleteDocumentResponse
    {
        public bool Deleted { get; set; }
        public string Path { get; set; } = string.Empty;
    }

    public class PruneResponse
    {
        public int Pruned { get; set; }
    }

    public class IndexResponse
    {
        public int Indexed { get; set; }
        public int Updated { get; set; }
        public int Skipped { get; set; }
        public int Failed { get; set; }
        public List<string> Errors { get; set; } = new();
    }

    #endregion
}