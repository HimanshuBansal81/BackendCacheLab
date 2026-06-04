# BackendCacheLab v1.0.0 Release Notes

BackendCacheLab v1.0.0 is the first public release of the project.

This release focuses on a clean educational implementation of an LRU cache with TTL in C#, plus a small API and benchmark suite that demonstrate why caching matters in backend systems.

## Highlights

- Generic `LruCache<TKey, TValue>` where `TKey : notnull`.
- Dictionary plus linked-list implementation for O(1) average cache operations.
- Most recently used entries tracked at the front of the list.
- Least recently used entries evicted from the back of the list.
- TTL support for time-based expiration.
- Cache statistics for hits, misses, evictions, expired removals, count, and capacity.
- Basic thread safety with a private lock.

## API Simulation

The minimal API includes a quote-generation endpoint:

```http
GET /quotes?origin=DEL&destination=BOM&weight=10&serviceType=Express
```

The endpoint simulates expensive quote calculation and caches repeated quote responses.

Additional endpoints:

```http
GET /cache/stats
DELETE /cache
```

## Benchmarks

The BenchmarkDotNet project compares:

- Quote calculation without cache.
- Quote lookup with cache.

The captured benchmark run shows the cached path avoiding the simulated expensive work and returning the cached quote with no allocation.

## Tests

The xUnit test suite covers:

- Cache miss.
- Cache hit.
- Updating existing keys.
- LRU eviction.
- Recently accessed item ordering.
- TTL expiry.
- Remove.
- Clear.
- Stats tracking.

## Intended Use

This repository is designed as:

- A learning project.
- A portfolio project.
- A technical blog companion.
- A readable reference for LRU and TTL cache behavior in C#.

