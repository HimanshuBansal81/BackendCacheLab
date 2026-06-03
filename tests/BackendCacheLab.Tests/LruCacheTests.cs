using BackendCacheLab.Core;

namespace BackendCacheLab.Tests;

public sealed class LruCacheTests
{
    [Fact]
    public void TryGet_WhenKeyDoesNotExist_ReturnsMiss()
    {
        var cache = new LruCache<string, string>(capacity: 2);

        var found = cache.TryGet("missing", out var value);

        Assert.False(found);
        Assert.Null(value);
        Assert.Equal(1, cache.CacheStats.Misses);
    }

    [Fact]
    public void TryGet_WhenKeyExists_ReturnsHit()
    {
        var cache = new LruCache<string, string>(capacity: 2);
        cache.Set("quote", "value");

        var found = cache.TryGet("quote", out var value);

        Assert.True(found);
        Assert.Equal("value", value);
        Assert.Equal(1, cache.CacheStats.Hits);
    }

    [Fact]
    public void Set_WhenKeyExists_UpdatesValueAndKeepsSingleEntry()
    {
        var cache = new LruCache<string, string>(capacity: 2);

        cache.Set("quote", "old");
        cache.Set("quote", "new");

        Assert.True(cache.TryGet("quote", out var value));
        Assert.Equal("new", value);
        Assert.Equal(1, cache.Count);
    }

    [Fact]
    public void Set_WhenCapacityIsReached_EvictsLeastRecentlyUsedEntry()
    {
        var cache = new LruCache<string, string>(capacity: 2);

        cache.Set("first", "A");
        cache.Set("second", "B");
        cache.Set("third", "C");

        Assert.False(cache.TryGet("first", out _));
        Assert.True(cache.TryGet("second", out _));
        Assert.True(cache.TryGet("third", out _));
        Assert.Equal(1, cache.CacheStats.Evictions);
    }

    [Fact]
    public void TryGet_MarksEntryAsRecentlyUsedSoItIsNotEvicted()
    {
        var cache = new LruCache<string, string>(capacity: 2);

        cache.Set("first", "A");
        cache.Set("second", "B");
        cache.TryGet("first", out _);
        cache.Set("third", "C");

        Assert.True(cache.TryGet("first", out _));
        Assert.False(cache.TryGet("second", out _));
        Assert.True(cache.TryGet("third", out _));
    }

    [Fact]
    public void TryGet_WhenEntryIsExpired_RemovesEntryAndTracksExpiredRemoval()
    {
        var timeProvider = new ManualTimeProvider();
        var cache = new LruCache<string, string>(capacity: 2, timeProvider);

        cache.Set("quote", "value", TimeSpan.FromSeconds(10));
        timeProvider.Advance(TimeSpan.FromSeconds(11));

        var found = cache.TryGet("quote", out var value);

        Assert.False(found);
        Assert.Null(value);
        Assert.Equal(0, cache.Count);
        Assert.Equal(1, cache.CacheStats.ExpiredRemovals);
        Assert.Equal(1, cache.CacheStats.Misses);
    }

    [Fact]
    public void Remove_WhenKeyExists_RemovesEntry()
    {
        var cache = new LruCache<string, string>(capacity: 2);
        cache.Set("quote", "value");

        var removed = cache.Remove("quote");

        Assert.True(removed);
        Assert.False(cache.TryGet("quote", out _));
        Assert.Equal(0, cache.Count);
    }

    [Fact]
    public void Clear_RemovesAllEntries()
    {
        var cache = new LruCache<string, string>(capacity: 2);
        cache.Set("first", "A");
        cache.Set("second", "B");

        cache.Clear();

        Assert.Equal(0, cache.Count);
        Assert.False(cache.TryGet("first", out _));
        Assert.False(cache.TryGet("second", out _));
    }

    [Fact]
    public void CacheStats_TracksHitsMissesEvictionsExpiredRemovalsCountAndCapacity()
    {
        var timeProvider = new ManualTimeProvider();
        var cache = new LruCache<string, string>(capacity: 2, timeProvider);

        cache.TryGet("missing", out _);
        cache.Set("first", "A");
        cache.TryGet("first", out _);
        cache.Set("second", "B", TimeSpan.FromSeconds(1));
        timeProvider.Advance(TimeSpan.FromSeconds(2));
        cache.TryGet("second", out _);
        cache.Set("third", "C");
        cache.Set("fourth", "D");

        var stats = cache.CacheStats;

        Assert.Equal(1, stats.Hits);
        Assert.Equal(2, stats.Misses);
        Assert.Equal(1, stats.Evictions);
        Assert.Equal(1, stats.ExpiredRemovals);
        Assert.Equal(2, stats.Count);
        Assert.Equal(2, stats.Capacity);
    }

    private sealed class ManualTimeProvider : TimeProvider
    {
        private DateTimeOffset _utcNow = new(2026, 5, 28, 0, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow()
        {
            return _utcNow;
        }

        public void Advance(TimeSpan timeSpan)
        {
            _utcNow = _utcNow.Add(timeSpan);
        }
    }
}
