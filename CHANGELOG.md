# Changelog

All notable changes to BackendCacheLab will be documented in this file.

The format is inspired by Keep a Changelog, and this project uses semantic versioning.

## [1.0.0] - 2026-06-04

### Added

- Generic `LruCache<TKey, TValue>` implementation.
- O(1) average lookup using `Dictionary<TKey, LinkedListNode<CacheEntry<TKey, TValue>>>`.
- O(1) usage tracking using `LinkedList<CacheEntry<TKey, TValue>>`.
- Capacity-based LRU eviction.
- Optional TTL support per cache entry.
- Expired item removal on access.
- Cache statistics for hits, misses, evictions, expired removals, count, and capacity.
- Basic thread safety using a private lock.
- Minimal API quote simulation.
- `GET /quotes` endpoint with `HIT`, `MISS`, and `MISS_EXPIRED` status behavior.
- `GET /cache/stats` endpoint.
- `DELETE /cache` endpoint.
- BenchmarkDotNet benchmark project.
- xUnit test suite for cache behavior.
- README, MIT license, contributing guide, and release notes.

