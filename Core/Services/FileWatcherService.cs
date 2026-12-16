using Microsoft.Extensions.Logging;
using RagServer.Configuration;

namespace RagServer.Services;

/// <summary>
/// Monitors configured directories for file changes and automatically re-indexes
/// modified Markdown and PDF files. Uses debouncing to avoid excessive re-indexing
/// when multiple files change in quick succession.
/// </summary>
public sealed class FileWatcherService : IAsyncDisposable
{
    private readonly IndexerService _indexer;
    private readonly RagOptions _options;
    private readonly ILogger<FileWatcherService> _logger;
    private readonly Dictionary<string, FileSystemWatcher> _watchers = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, System.Timers.Timer> _debounceTimers = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _lock = new();
    private bool _disposed;

    public FileWatcherService(
        IndexerService indexer,
        RagOptions options,
        ILogger<FileWatcherService> logger)
    {
        _indexer = indexer;
        _options = options;
        _logger = logger;
    }

    /// <summary>
    /// Starts watching the specified directory for changes to Markdown and PDF files.
    /// </summary>
    public void Watch(string directory)
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(FileWatcherService));

        if (!Directory.Exists(directory))
        {
            _logger.LogWarning("Cannot watch non-existent directory: {Directory}", directory);
            return;
        }

        lock (_lock)
        {
            if (_watchers.ContainsKey(directory))
            {
                _logger.LogDebug("Already watching directory: {Directory}", directory);
                return;
            }

            try
            {
                var watcher = new FileSystemWatcher(directory)
                {
                    NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.Size,
                    IncludeSubdirectories = true,
                    EnableRaisingEvents = true
                };

                // Filter for supported file types
                watcher.Filter = "*.*";

                watcher.Changed += OnFileChanged;
                watcher.Created += OnFileCreated;
                watcher.Deleted += OnFileDeleted;
                watcher.Renamed += OnFileRenamed;

                _watchers[directory] = watcher;
                _logger.LogInformation("Started watching directory: {Directory}", directory);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to start watching directory: {Directory}", directory);
                throw;
            }
        }
    }

    /// <summary>
    /// Stops watching all configured directories.
    /// </summary>
    public void StopAll()
    {
        lock (_lock)
        {
            foreach (var watcher in _watchers.Values)
            {
                watcher.EnableRaisingEvents = false;
                watcher.Changed -= OnFileChanged;
                watcher.Created -= OnFileCreated;
                watcher.Deleted -= OnFileDeleted;
                watcher.Renamed -= OnFileRenamed;
                watcher.Dispose();
            }

            _watchers.Clear();

            foreach (var timer in _debounceTimers.Values)
            {
                timer.Stop();
                timer.Dispose();
            }

            _debounceTimers.Clear();
        }
    }

    private void OnFileChanged(object sender, FileSystemEventArgs e)
        => HandleFileChange(e.FullPath);

    private void OnFileCreated(object sender, FileSystemEventArgs e)
        => HandleFileChange(e.FullPath);

    private void OnFileDeleted(object sender, FileSystemEventArgs e)
    {
        // For deletions, we could trigger a prune operation, but for now just log
        _logger.LogDebug("File deleted: {Path}", e.FullPath);
    }

    private void OnFileRenamed(object sender, RenamedEventArgs e)
    {
        _logger.LogDebug("File renamed: {OldPath} -> {NewPath}", e.OldFullPath, e.FullPath);
        // Treat rename as a change to the new path
        HandleFileChange(e.FullPath);
    }

    private void HandleFileChange(string filePath)
    {
        // Only process supported file types
        var extension = Path.GetExtension(filePath).ToLowerInvariant();
        if (extension is not (".md" or ".markdown" or ".pdf"))
            return;

        lock (_lock)
        {
            if (_disposed)
                return;

            // Debounce: cancel existing timer and start a new one
            if (_debounceTimers.TryGetValue(filePath, out var existingTimer))
            {
                existingTimer.Stop();
                existingTimer.Dispose();
            }

            var timer = new System.Timers.Timer(2000) // 2 second debounce
            {
                AutoReset = false
            };

            timer.Elapsed += async (s, e) =>
            {
                timer.Stop();
                timer.Dispose();

                lock (_lock)
                {
                    _debounceTimers.Remove(filePath);
                }

                try
                {
                    _logger.LogDebug("Re-indexing changed file: {Path}", filePath);
                    await _indexer.IndexAsync(filePath, CancellationToken.None);
                    _logger.LogInformation("Successfully re-indexed: {Path}", filePath);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to re-index changed file: {Path}", filePath);
                }
            };

            timer.Start();
            _debounceTimers[filePath] = timer;
        }
    }

    public ValueTask DisposeAsync()
    {
        if (!_disposed)
        {
            _disposed = true;
            StopAll();
        }

        return ValueTask.CompletedTask;
    }
}