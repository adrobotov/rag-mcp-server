using System.Collections.Concurrent;

namespace RagServer.Services;

/// <summary>
/// Thread-safe LRU cache for embedding vectors. Uses a combination of a concurrent dictionary
/// for fast lookups and a linked list for LRU eviction. Limits memory usage while improving
/// performance for frequently repeated queries.
/// </summary>
public sealed class EmbeddingCache : IDisposable
{
    private readonly ConcurrentDictionary<string, CacheEntry> _cache = new(StringComparer.OrdinalIgnoreCase);
    private readonly LinkedList<string> _lruList = new();
    private readonly object _lruLock = new();
    private readonly int _maxEntries;
    private readonly long _maxMemoryBytes;
    private long _currentMemoryBytes;
    private bool _disposed;

    public EmbeddingCache(int maxEntries = 1000, long maxMemoryBytes = 100 * 1024 * 1024) // 100MB default
    {
        _maxEntries = maxEntries;
        _maxMemoryBytes = maxMemoryBytes;
    }

    public bool TryGet(string key, out float[]? embedding)
    {
        if (_disposed)
        {
            embedding = null;
            return false;
        }

        if (_cache.TryGetValue(key, out var entry))
        {
            // Move to front of LRU list
            lock (_lruLock)
            {
                if (entry.Node is not null)
                {
                    _lruList.Remove(entry.Node);
                    _lruList.AddFirst(entry.Node);
                    entry.Node = _lruList.First;
                }
            }

            embedding = entry.Value;
            return true;
        }

        embedding = null;
        return false;
    }

    public void Set(string key, float[] embedding)
    {
        if (_disposed)
            return;

        var memorySize = EstimateMemorySize(embedding);

        // Check if we need to evict
        while (_cache.Count >= _maxEntries || _currentMemoryBytes + memorySize > _maxMemoryBytes)
        {
            if (!EvictLeastRecentlyUsed())
                break; // No more entries to evict
        }

        var entry = new CacheEntry(embedding);

        if (_cache.TryAdd(key, entry))
        {
            lock (_lruLock)
            {
                _lruList.AddFirst(key);
                entry.Node = _lruList.First;
            }

            Interlocked.Add(ref _currentMemoryBytes, memorySize);
        }
    }

    public void Remove(string key)
    {
        if (_disposed)
            return;

        if (_cache.TryRemove(key, out var entry))
        {
            lock (_lruLock)
            {
                if (entry.Node.List != null)
                    _lruList.Remove(entry.Node);
            }

            Interlocked.Add(ref _currentMemoryBytes, -EstimateMemorySize(entry.Value));
        }
    }

    public void Clear()
    {
        if (_disposed)
            return;

        _cache.Clear();
        lock (_lruLock)
        {
            _lruList.Clear();
        }
        Interlocked.Exchange(ref _currentMemoryBytes, 0);
    }

    public int Count => _cache.Count;
    public long MemoryUsage => Interlocked.Read(ref _currentMemoryBytes);

    private bool EvictLeastRecentlyUsed()
    {
        lock (_lruLock)
        {
            var lastNode = _lruList.Last;
            if (lastNode is null)
                return false;

            var key = lastNode.Value;
            if (_cache.TryRemove(key, out var entry))
            {
                _lruList.Remove(lastNode);
                Interlocked.Add(ref _currentMemoryBytes, -EstimateMemorySize(entry.Value));
                return true;
            }

            return false;
        }
    }

    private static long EstimateMemorySize(float[] array)
    {
        // Array object overhead + data size
        return System.Runtime.InteropServices.Marshal.SizeOf<Array>() + ((long)array.Length * sizeof(float));
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _disposed = true;
            Clear();
        }
    }

    private sealed class CacheEntry
    {
        public float[] Value { get; }
        public LinkedListNode<string>? Node { get; set; }

        public CacheEntry(float[] value)
        {
            Value = value;
        }
    }
}