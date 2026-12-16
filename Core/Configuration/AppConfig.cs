using System.Text.Json;

namespace RagServer.Configuration;

/// <summary>
/// Reads configuration from a JSON file with environment variables taking precedence.
/// The file is located via RAG_CONFIG, or looked up as appsettings.json in the current
/// directory and next to the executable. Uses caching with file system watcher for
/// automatic reload when the config file changes.
/// </summary>
public static class AppConfig
{
    private const string ConfigFileName = "appsettings.json";
    private static readonly object Lock = new();
    private static IReadOnlyDictionary<string, string?>? _cachedValues;
    private static string? _cachedFilePath;
    private static FileSystemWatcher? _watcher;
    private static DateTime _lastCacheTime = DateTime.MinValue;
    private static readonly TimeSpan CacheTimeout = TimeSpan.FromSeconds(5);

    /// <summary>Environment variable wins over the JSON file.</summary>
    public static string? Get(string name)
        => Environment.GetEnvironmentVariable(name) ?? GetCachedFileValues().GetValueOrDefault(name);

    public static int GetInt(string name, int fallback)
    {
        var value = Get(name);
        return int.TryParse(value, out var parsed) && parsed > 0 ? parsed : fallback;
    }

    /// <summary>
    /// Invalidates the cache, forcing a reload on the next access.
    /// Useful for testing when config files are modified.
    /// </summary>
    public static void InvalidateCache()
    {
        lock (Lock)
        {
            _lastCacheTime = DateTime.MinValue;
        }
    }

    private static IReadOnlyDictionary<string, string?> GetCachedFileValues()
    {
        lock (Lock)
        {
            var now = DateTime.UtcNow;
            
            // Return cached values if they're fresh enough
            if (_cachedValues is not null && (now - _lastCacheTime) < CacheTimeout)
                return _cachedValues;

            var path = FindFile();
            
            // If file was removed or path changed, invalidate cache
            if (path is null)
            {
                _cachedValues = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
                _cachedFilePath = null;
                _lastCacheTime = now;
                DisposeWatcher();
                return _cachedValues;
            }

            // If file path changed, setup new watcher
            if (_cachedFilePath != path)
            {
                _cachedFilePath = path;
                SetupWatcher(path);
            }

            _cachedValues = LoadFile(path);
            _lastCacheTime = now;
            return _cachedValues;
        }
    }

    private static void SetupWatcher(string filePath)
    {
        DisposeWatcher();

        try
        {
            var directory = Path.GetDirectoryName(filePath);
            var fileName = Path.GetFileName(filePath);
            
            if (directory is not null && Directory.Exists(directory))
            {
                _watcher = new FileSystemWatcher(directory, fileName)
                {
                    NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName,
                    EnableRaisingEvents = true
                };

                _watcher.Changed += (s, e) => InvalidateCache();
                _watcher.Deleted += (s, e) => InvalidateCache();
                _watcher.Renamed += (s, e) => InvalidateCache();
            }
        }
        catch
        {
            // Watcher setup failed - caching will still work with timeout
        }
    }

    private static void DisposeWatcher()
    {
        if (_watcher is not null)
        {
            _watcher.EnableRaisingEvents = false;
            _watcher.Changed -= OnFileChanged;
            _watcher.Deleted -= OnFileChanged;
            _watcher.Renamed -= OnFileRenamed;
            _watcher.Dispose();
            _watcher = null;
        }
    }

    private static void OnFileChanged(object sender, FileSystemEventArgs e) => InvalidateCache();
    private static void OnFileRenamed(object sender, RenamedEventArgs e) => InvalidateCache();

    private static void InvalidateCache()
    {
        lock (Lock)
        {
            _lastCacheTime = DateTime.MinValue;
        }
    }

    private static IReadOnlyDictionary<string, string?> LoadFile(string path)
    {
        if (!File.Exists(path))
            return new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

        try
        {
            using var document = JsonDocument.Parse(File.ReadAllText(path));
            var values = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

            foreach (var property in document.RootElement.EnumerateObject())
            {
                values[property.Name] = property.Value.ValueKind is JsonValueKind.String
                    ? property.Value.GetString()
                    : property.Value.GetRawText();
            }

            return values;
        }
        catch
        {
            // If file is invalid JSON, return empty dictionary
            return new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        }
    }

    private static string? FindFile()
    {
        var explicitPath = Environment.GetEnvironmentVariable("RAG_CONFIG");
        if (!string.IsNullOrWhiteSpace(explicitPath))
        {
            if (!File.Exists(explicitPath))
                throw new FileNotFoundException($"RAG_CONFIG points to a missing file: {explicitPath}", explicitPath);
            return explicitPath;
        }

        var candidates = new[]
        {
            Path.Combine(Environment.CurrentDirectory, ConfigFileName),
            Path.Combine(AppContext.BaseDirectory, ConfigFileName),
        };

        return candidates.FirstOrDefault(File.Exists);
    }
}