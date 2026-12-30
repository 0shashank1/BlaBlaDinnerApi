using Microsoft.Extensions.Caching.Memory;

namespace BlaBlaDinner.Api.IntegrationTests.Infrastructure;

/// <summary>
/// Memory cache used by response caching in integration tests. Reset() evicts cached
/// responses so each test observes only the data it seeded.
/// </summary>
public sealed class ResettableMemoryCache : IMemoryCache
{
    private readonly MemoryCache _inner = new(new MemoryCacheOptions());

    public void Reset() => _inner.Compact(1.0);

    public bool TryGetValue(object key, out object? value) => _inner.TryGetValue(key, out value);

    public ICacheEntry CreateEntry(object key) => _inner.CreateEntry(key);

    public void Remove(object key) => _inner.Remove(key);

    public void Dispose() => _inner.Dispose();
}
