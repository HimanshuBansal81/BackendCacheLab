namespace BackendCacheLab.Core;

internal sealed record CacheEntry<TKey, TValue>(
    TKey Key,
    TValue Value,
    DateTimeOffset? ExpiresAt)
    where TKey : notnull;
