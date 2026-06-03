# BackendCacheLab

BackendCacheLab is a public GitHub-ready .NET demo that shows how an LRU cache with TTL can help backend systems avoid repeated expensive work. The sample domain is shipment quote generation: calculating the same quote repeatedly is simulated as expensive, then cached behind a minimal API.

## Why This Project Exists

Backend services often repeat work for identical requests: pricing, permissions, configuration lookups, route planning, feature flags, or external API calls. A small in-memory cache can reduce latency and CPU cost when the same inputs appear repeatedly.

This project keeps the cache implementation readable and production-inspired without hiding the important mechanics behind a framework cache.

## What Is an LRU Cache?

LRU means least recently used. When the cache reaches capacity, it evicts the item that has gone the longest without being read or written.

In this implementation:

- The most recently used item is at the front of the linked list.
- The least recently used item is at the back of the linked list.
- A successful `TryGet` moves the item to the front.
- A `Set` for an existing key updates the value and moves it to the front.

## Why Dictionary + LinkedList?

The cache combines two data structures:

- `Dictionary<TKey, LinkedListNode<CacheEntry<TKey, TValue>>>` gives O(1) key lookup.
- `LinkedList<CacheEntry<TKey, TValue>>` gives O(1) movement to the front and O(1) removal from the back.

The dictionary points directly to linked-list nodes, so the cache can find an entry and reorder it without scanning.

## TTL vs LRU Eviction

LRU eviction is about capacity. If the cache is full, the least recently used item is removed to make room.

TTL expiration is about time. An item can expire even if the cache is not full. Expired items are removed when accessed, and those removals are tracked separately in `ExpiredRemovals`.

## Project Structure

```text
BackendCacheLab.sln
src/
  BackendCacheLab.Core/        LRU cache, stats, quote demo logic
  BackendCacheLab.Api/         Minimal API using the cache
  BackendCacheLab.Benchmarks/  BenchmarkDotNet cache comparison
tests/
  BackendCacheLab.Tests/       xUnit tests for cache behavior and stats
```

## Run the API

```bash
dotnet run --project src/BackendCacheLab.Api --urls http://localhost:5000
```

Request a quote:

```bash
curl "http://localhost:5000/quotes?origin=DEL&destination=BOM&weight=10&serviceType=Express"
```

You can choose a different port by changing the `--urls` value.

## API Endpoints

### `GET /quotes`

Query parameters:

- `origin`
- `destination`
- `weight`
- `serviceType`

Example response on first request:

```json
{
  "origin": "DEL",
  "destination": "BOM",
  "weight": 10,
  "serviceType": "Express",
  "price": 157.55,
  "cacheStatus": "MISS",
  "generatedAt": "2026-05-28T09:30:00.0000000+00:00"
}
```

Example response when the same request is served from cache:

```json
{
  "origin": "DEL",
  "destination": "BOM",
  "weight": 10,
  "serviceType": "Express",
  "price": 157.55,
  "cacheStatus": "HIT",
  "generatedAt": "2026-05-28T09:30:00.0000000+00:00"
}
```

If an expired cached item is discovered during lookup, `cacheStatus` is returned as `MISS_EXPIRED`.

### `GET /cache/stats`

Returns cache counters:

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

### `DELETE /cache`

Clears all cached quote responses.

## Run Tests

```bash
dotnet test
```

The tests cover cache misses, hits, updates, LRU eviction, recent-access ordering, TTL expiry, remove, clear, and stats tracking.

## Run Benchmarks

```bash
dotnet run --project src/BackendCacheLab.Benchmarks -c Release
```

The benchmarks compare repeated quote calculation with and without cache lookup.

## Complexity

| Operation | Average Complexity | Notes |
| --- | ---: | --- |
| `TryGet` hit | O(1) | Dictionary lookup plus linked-list move to front |
| `TryGet` miss | O(1) | Dictionary lookup |
| `Set` existing key | O(1) | Update node and move to front |
| `Set` new key under capacity | O(1) | Add dictionary entry and front node |
| `Set` new key at capacity | O(1) | Remove back node, add front node |
| `Remove` | O(1) | Dictionary lookup plus linked-list removal |
| `Clear` | O(n) | Clears all stored entries |
| `CacheStats` | O(1) | Returns a snapshot |

## Design Notes

- Public cache methods are protected by a private lock for basic thread safety.
- `CacheStats` is exposed as a snapshot so callers do not observe partially updated counters.
- TTL removals and LRU evictions are counted separately because they answer different operational questions.
- The quote calculator is deterministic for the same request values, which makes API behavior and benchmarks easier to reason about.
