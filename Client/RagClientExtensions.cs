using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace RagServer.Client
{
    /// <summary>
    /// Extension methods for RagClient
    /// </summary>
    public static class RagClientExtensions
    {
        /// <summary>
        /// Search and return only the content of results
        /// </summary>
        public static async Task<IEnumerable<string>> SearchContentAsync(
            this RagClient client,
            string query,
            int limit = 10,
            CancellationToken cancellationToken = default)
        {
            var response = await client.SearchAsync(query, limit, cancellationToken: cancellationToken);
            return response.Results.Select(r => r.Content);
        }

        /// <summary>
        /// Search and return only the paths of results
        /// </summary>
        public static async Task<IEnumerable<string>> SearchPathsAsync(
            this RagClient client,
            string query,
            int limit = 10,
            CancellationToken cancellationToken = default)
        {
            var response = await client.SearchAsync(query, limit, cancellationToken: cancellationToken);
            return response.Results.Select(r => r.Path).Distinct();
        }

        /// <summary>
        /// Search with a minimum score threshold
        /// </summary>
        public static async Task<IEnumerable<SearchResult>> SearchByScoreAsync(
            this RagClient client,
            string query,
            double minScore,
            int limit = 10,
            CancellationToken cancellationToken = default)
        {
            var response = await client.SearchAsync(query, limit, cancellationToken: cancellationToken);
            return response.Results.Where(r => r.Score >= minScore);
        }

        /// <summary>
        /// Index multiple paths sequentially
        /// </summary>
        public static async Task<IndexSummary> IndexMultipleAsync(
            this RagClient client,
            IEnumerable<string> paths,
            CancellationToken cancellationToken = default)
        {
            var summary = new IndexSummary();

            foreach (var path in paths)
            {
                try
                {
                    var response = await client.IndexAsync(path, cancellationToken);
                    summary.Indexed += response.Indexed;
                    summary.Updated += response.Updated;
                    summary.Skipped += response.Skipped;
                    summary.Failed += response.Failed;
                    summary.Errors.AddRange(response.Errors);
                }
                catch (Exception ex)
                {
                    summary.Failed++;
                    summary.Errors.Add($"Failed to index {path}: {ex.Message}");
                }
            }

            return summary;
        }
    }

    /// <summary>
    /// Summary of multiple indexing operations
    /// </summary>
    public class IndexSummary
    {
        public int Indexed { get; set; }
        public int Updated { get; set; }
        public int Skipped { get; set; }
        public int Failed { get; set; }
        public List<string> Errors { get; set; } = new();

        public int Total => Indexed + Updated + Skipped + Failed;
    }
}