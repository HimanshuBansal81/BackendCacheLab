# BackendCacheLab

Most developers use caches. Far fewer understand how cache eviction works.

**BackendCacheLab explores the algorithms behind caching by implementing an LRU cache with TTL from scratch in C# and then using it inside a small backend API.**

It is a .NET 8 learning and portfolio project for backend developers who want to understand why caches improve latency, how LRU eviction works, and why `Dictionary` plus `LinkedList` is a classic O(1) cache design.

## Overview

BackendCacheLab contains:

- A generic `LruCache<TKey, TValue>` implementation.
- Optional TTL expiration per cache entry.
- Cache statistics for hits, misses, evictions, and expired removals.
- A minimal API that simulates quote generation.
- BenchmarkDotNet benchmarks comparing cached vs uncached quote calculation.
- xUnit tests covering cache behavior.

The demo API answers shipment quote requests such as:

```http
GET /quotes?origin=DEL&destination=BOM&weight=10&serviceType=Express
```

The first request performs the simulated expensive calculation. Repeating the same request returns the cached response.

## Why Build This Instead of Using Redis?

In production, Redis, Memcached, or a managed distributed cache is often the right choice. This project is not trying to replace them.

BackendCacheLab exists to explain the mechanics behind caching:

- How a cache decides what to evict.
- Why O(1) lookup matters.
- How access order is tracked.
- How TTL expiration differs from capacity eviction.
- What cache hit/miss statistics tell you about backend behavior.

Think of this as a small lab for understanding cache internals before reaching for infrastructure.

## Architecture

```text
Client
  |
  v
BackendCacheLab.Api
  |
  |-- checks LruCache<QuoteRequest, QuoteResult>
  |
  |-- HIT  -> returns cached QuoteResult
  |
  |-- MISS -> runs QuoteCalculator.CalculateExpensive()
              stores result with TTL
              returns new QuoteResult

BackendCacheLab.Core
  |
  |-- LruCache<TKey, TValue>
  |-- CacheStats
  |-- Quote simulation types

BackendCacheLab.Benchmarks
  |
  |-- compares quote calculation with and without cache

BackendCacheLab.Tests
  |
  |-- verifies LRU, TTL, remove, clear, and stats behavior
```

## Features

- Generic cache: `LruCache<TKey, TValue>` where `TKey : notnull`.
- O(1) average lookup using `Dictionary<TKey, LinkedListNode<CacheEntry<TKey, TValue>>>`.
- O(1) recency updates using `LinkedList<CacheEntry<TKey, TValue>>`.
- Most recently used item stored at the front.
- Least recently used item stored at the back.
- Capacity-based LRU eviction.
- Optional TTL per cache entry.
- Expired entries removed on access.
- Cache statistics snapshot.
- Basic thread safety using a private lock.
- XML comments for public cache APIs.
- Minimal API quote simulation.
- BenchmarkDotNet benchmarks.
- xUnit test coverage.

## Project Structure

```text
BackendCacheLab.sln
README.md
LICENSE
CONTRIBUTING.md
CHANGELOG.md
RELEASE_NOTES_v1.md
docs/
  screenshots/
    benchmark-detailed-results.png
    benchmark-summary.png
src/
  BackendCacheLab.Core/
    LruCache.cs
    CacheEntry.cs
    CacheStats.cs
    Quotes/
  BackendCacheLab.Api/
    Program.cs
  BackendCacheLab.Benchmarks/
    Program.cs
tests/
  BackendCacheLab.Tests/
    LruCacheTests.cs
```

## How It Works

The cache combines two data structures:

```csharp
private readonly Dictionary<TKey, LinkedListNode<CacheEntry<TKey, TValue>>> _entries = new();
private readonly LinkedList<CacheEntry<TKey, TValue>> _usageOrder = new();
```

The dictionary answers: **where is this key?**

The linked list answers: **which item was used least recently?**

When a value is added or read successfully, its node moves to the front of the list:

```text
Front = most recently used
Back  = least recently used
```

For example, with capacity `3`:

```text
Set A -> A
Set B -> B, A
Set C -> C, B, A
Get A -> A, C, B
Set D -> D, A, C
```

`B` is evicted because it was at the back when `D` was added.

The key cache operations are:

```csharp
public bool TryGet(TKey key, out TValue? value)
public void Set(TKey key, TValue value)
public void Set(TKey key, TValue value, TimeSpan ttl)
public bool Remove(TKey key)
public void Clear()
```

On a cache hit:

```text
dictionary lookup
  -> check TTL
  -> move linked-list node to front
  -> increment Hits
  -> return cached value
```

On a cache miss:

```text
dictionary lookup fails
  -> increment Misses
  -> return false
```

On an expired entry:

```text
dictionary lookup succeeds
  -> TTL check fails
  -> remove node from dictionary and linked list
  -> increment ExpiredRemovals and Misses
  -> return false
```

## LRU vs TTL

LRU eviction and TTL expiration solve different problems.

| Concept | Trigger | Purpose | Stat |
| --- | --- | --- | --- |
| LRU eviction | Cache reaches capacity | Frees space by removing the least recently used item | `Evictions` |
| TTL expiration | Cached item is older than its allowed lifetime | Prevents stale data from being served | `ExpiredRemovals` |

LRU is about memory pressure. TTL is about freshness.

An item can be evicted before it expires if the cache fills up. An item can expire even if the cache has plenty of space.

## Complexity Analysis

| Operation | Complexity |
| --- | ---: |
| Get | O(1) |
| Set | O(1) |
| Evict | O(1) |
| Remove | O(1) |
| Clear | O(n) |
| Stats snapshot | O(1) |

Why this works:

- Dictionary lookup is O(1) on average.
- The dictionary stores direct references to linked-list nodes.
- Linked-list node removal and insertion at the front are O(1).
- The least recently used item is always available as `LinkedList.Last`.

## Running the API

```bash
dotnet run --project src/BackendCacheLab.Api --urls http://localhost:5000
```

Request a quote:

```bash
curl "http://localhost:5000/quotes?origin=DEL&destination=BOM&weight=10&serviceType=Express"
```

View cache stats:

```bash
curl "http://localhost:5000/cache/stats"
```

Clear the cache:

```bash
curl -X DELETE "http://localhost:5000/cache"
```

## Running Tests

```bash
dotnet test
```

The tests cover:

- Cache miss.
- Cache hit.
- Updating an existing key.
- LRU eviction.
- Recently accessed item is not evicted.
- TTL expiry.
- Remove.
- Clear.
- Stats tracking.

## Running Benchmarks

```bash
dotnet run --project src/BackendCacheLab.Benchmarks -c Release
```

The benchmark compares repeated quote calculation with and without cache lookup.

## Sample Responses

First request:

```json
{
  "origin": "DEL",
  "destination": "BOM",
  "weight": 10,
  "serviceType": "Express",
  "price": 144.72,
  "cacheStatus": "MISS",
  "generatedAt": "2026-05-27T19:35:49.565955+00:00"
}
```

Repeated request:

```json
{
  "origin": "DEL",
  "destination": "BOM",
  "weight": 10,
  "serviceType": "Express",
  "price": 144.72,
  "cacheStatus": "HIT",
  "generatedAt": "2026-05-27T19:35:49.565955+00:00"
}
```

Cache stats:

```json
{
  "hits": 1,
  "misses": 1,
  "evictions": 0,
  "expiredRemovals": 0,
  "count": 1,
  "capacity": 100
}
```

The unchanged `generatedAt` value on a repeated request shows that the API returned the cached quote instead of calculating a new one.

## Benchmark Results

Benchmark environment from the captured run:

- BenchmarkDotNet `0.13.12`
- .NET SDK `8.0.125`
- Runtime `.NET 8.0.25`
- macOS `15.7.5`
- Apple M4, Arm64 RyuJIT

![Benchmark detailed results](docs/screenshots/benchmark-detailed-results.png)

![Benchmark summary](docs/screenshots/benchmark-summary.png)

Readable summary:

| Method | Mean | Allocation | What it means |
| --- | ---: | ---: | --- |
| `WithoutCache` | 114,871.93 ns | 624 B | Recalculates the quote every time |
| `WithCache` | 28.45 ns | 0 B | Returns the already cached quote |

The cached path is dramatically faster in this benchmark because it avoids the simulated expensive quote calculation and returns an existing object from memory.

## Lessons Learned

- Caching is not just storage; it is a policy decision.
- `Dictionary` plus `LinkedList` is a practical way to implement O(1) LRU behavior.
- LRU protects capacity, while TTL protects freshness.
- Cache stats make behavior visible instead of mysterious.
- Benchmarks are useful only when the scenario matches the real access pattern.
- A small, well-tested implementation can explain backend performance concepts clearly.

## Future Improvements

- Add optional maximum item size or weighted capacity.
- Add a background cleanup strategy for expired entries.
- Add async quote simulation to model external services.
- Add OpenAPI/Swagger documentation for the API.
- Add GitHub Actions for build, test, and benchmark smoke checks.
- Add API screenshots for `MISS`, `HIT`, and `/cache/stats` examples.

