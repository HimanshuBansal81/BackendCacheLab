namespace BackendCacheLab.Core;

/// <summary>
/// A thread-safe least-recently-used cache with optional per-entry TTL support.
/// </summary>
/// <typeparam name="TKey">The cache key type.</typeparam>
/// <typeparam name="TValue">The cache value type.</typeparam>
public sealed class LruCache<TKey, TValue>
    where TKey : notnull
{
    private readonly Dictionary<TKey, LinkedListNode<CacheEntry<TKey, TValue>>> _entries = new();
    private readonly LinkedList<CacheEntry<TKey, TValue>> _usageOrder = new();
    private readonly TimeProvider _timeProvider;
    private readonly object _lock = new();
    private long _hits;
    private long _misses;
    private long _evictions;
    private long _expiredRemovals;

    /// <summary>
    /// Initializes a new instance of the <see cref="LruCache{TKey, TValue}"/> class.
    /// </summary>
    /// <param name="capacity">The maximum number of items the cache can hold.</param>
    /// <param name="timeProvider">The time provider used to evaluate TTL expiration.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when capacity is less than one.</exception>
    public LruCache(int capacity, TimeProvider? timeProvider = null)
    {
        if (capacity < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity), "Capacity must be greater than zero.");
        }

        Capacity = capacity;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    /// <summary>
    /// Gets the maximum number of items the cache can hold.
    /// </summary>
    public int Capacity { get; }

    /// <summary>
    /// Gets the number of items currently stored in the cache.
    /// </summary>
    public int Count
    {
        get
        {
            lock (_lock)
            {
                return _entries.Count;
            }
        }
    }

    /// <summary>
    /// Gets a snapshot of cache usage counters and current cache size.
    /// </summary>
    public CacheStats CacheStats
    {
        get
        {
            lock (_lock)
            {
                return CreateStatsSnapshot();
            }
        }
    }

    /// <summary>
    /// Attempts to get a value from the cache and marks the entry as most recently used.
    /// </summary>
    /// <param name="key">The key to look up.</param>
    /// <param name="value">The cached value when the key exists and is not expired; otherwise the default value.</param>
    /// <returns><c>true</c> when the key exists and is not expired; otherwise <c>false</c>.</returns>
    public bool TryGet(TKey key, out TValue? value)
    {
        lock (_lock)
        {
            if (!_entries.TryGetValue(key, out var node))
            {
                _misses++;
                value = default;
                return false;
            }

            if (IsExpired(node.Value))
            {
                RemoveNode(node);
                _expiredRemovals++;
                _misses++;
                value = default;
                return false;
            }

            _usageOrder.Remove(node);
            _usageOrder.AddFirst(node);
            _hits++;
            value = node.Value.Value;
            return true;
        }
    }

    /// <summary>
    /// Adds or updates a cache value without a TTL.
    /// </summary>
    /// <param name="key">The key to add or update.</param>
    /// <param name="value">The value to cache.</param>
    public void Set(TKey key, TValue value)
    {
        SetCore(key, value, ttl: null);
    }

    /// <summary>
    /// Adds or updates a cache value with a TTL.
    /// </summary>
    /// <param name="key">The key to add or update.</param>
    /// <param name="value">The value to cache.</param>
    /// <param name="ttl">How long the value should remain valid.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when ttl is zero or negative.</exception>
    public void Set(TKey key, TValue value, TimeSpan ttl)
    {
        if (ttl <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(ttl), "TTL must be greater than zero.");
        }

        SetCore(key, value, ttl);
    }

    /// <summary>
    /// Removes a cache entry by key.
    /// </summary>
    /// <param name="key">The key to remove.</param>
    /// <returns><c>true</c> when an entry was removed; otherwise <c>false</c>.</returns>
    public bool Remove(TKey key)
    {
        lock (_lock)
        {
            if (!_entries.TryGetValue(key, out var node))
            {
                return false;
            }

            RemoveNode(node);
            return true;
        }
    }

    /// <summary>
    /// Removes all entries from the cache while preserving usage counters.
    /// </summary>
    public void Clear()
    {
        lock (_lock)
        {
            _entries.Clear();
            _usageOrder.Clear();
        }
    }

    private void SetCore(TKey key, TValue value, TimeSpan? ttl)
    {
        lock (_lock)
        {
            DateTimeOffset? expiresAt = ttl is null ? null : _timeProvider.GetUtcNow().Add(ttl.Value);

            if (_entries.TryGetValue(key, out var existingNode))
            {
                _usageOrder.Remove(existingNode);
                existingNode.Value = new CacheEntry<TKey, TValue>(key, value, expiresAt);
                _usageOrder.AddFirst(existingNode);
                return;
            }

            if (_entries.Count >= Capacity)
            {
                EvictLeastRecentlyUsed();
            }

            var node = new LinkedListNode<CacheEntry<TKey, TValue>>(
                new CacheEntry<TKey, TValue>(key, value, expiresAt));

            _usageOrder.AddFirst(node);
            _entries[key] = node;
        }
    }

    private bool IsExpired(CacheEntry<TKey, TValue> entry)
    {
        return entry.ExpiresAt is not null && entry.ExpiresAt <= _timeProvider.GetUtcNow();
    }

    private void EvictLeastRecentlyUsed()
    {
        var node = _usageOrder.Last;
        if (node is null)
        {
            return;
        }

        RemoveNode(node);
        _evictions++;
    }

    private void RemoveNode(LinkedListNode<CacheEntry<TKey, TValue>> node)
    {
        _usageOrder.Remove(node);
        _entries.Remove(node.Value.Key);
    }

    private CacheStats CreateStatsSnapshot()
    {
        return new CacheStats(_hits, _misses, _evictions, _expiredRemovals, _entries.Count, Capacity);
    }
}
