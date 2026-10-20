using Movieverse.Caching;
using Moq;

namespace Movieverse.Tests;

public class CacheTests
{
    [Fact]
    public async Task GetOrCreateAsync_WhenSameKeyIsRequestedConcurrently_LoadsOnce()
    {
        var localCache = new Mock<ILocalCache>();
        localCache.Setup(cache => cache.GetAsync("details")).ReturnsAsync((string?)null);
        var cache = new Cache<string>(localCache.Object, "details", noExpiry: true);
        var loadStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var completeLoad = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var loadCount = 0;

        Task<string> LoadAsync()
        {
            Interlocked.Increment(ref loadCount);
            loadStarted.TrySetResult();
            return completeLoad.Task;
        }

        var firstRequest = cache.GetOrCreateAsync("movie-1", LoadAsync);
        await loadStarted.Task;
        var secondRequest = cache.GetOrCreateAsync("movie-1", LoadAsync);

        completeLoad.SetResult("movie details");
        var results = await Task.WhenAll(firstRequest, secondRequest);

        Assert.Equal(1, loadCount);
        Assert.Equal(new[] { "movie details", "movie details" }, results);
    }

    [Fact]
    public async Task GetOrCreateAsync_AfterLoadCompletes_UsesCachedValue()
    {
        var localCache = new Mock<ILocalCache>();
        localCache.Setup(cache => cache.GetAsync("details")).ReturnsAsync((string?)null);
        var cache = new Cache<string>(localCache.Object, "details", noExpiry: true);
        var loadCount = 0;

        var first = await cache.GetOrCreateAsync("movie-1", () =>
        {
            loadCount++;
            return Task.FromResult("movie details");
        });
        var second = await cache.GetOrCreateAsync("movie-1", () =>
        {
            loadCount++;
            return Task.FromResult("unexpected");
        });

        Assert.Equal("movie details", first);
        Assert.Equal("movie details", second);
        Assert.Equal(1, loadCount);
    }
}
