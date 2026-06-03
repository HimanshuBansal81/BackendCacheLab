namespace BackendCacheLab.Core;

/// <summary>
/// Represents a snapshot of cache usage counters and current cache size.
/// </summary>
public sealed record CacheStats(
    long Hits,
    long Misses,
    long Evictions,
    long ExpiredRemovals,
    int Count,
    int Capacity);
