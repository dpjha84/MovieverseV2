using Moq;
using Movieverse.Caching;
using Movieverse.Models;
using Movieverse.Services;
using System.Text.Json;

namespace Movieverse.Tests;

public class StorageServiceTests
{
    private readonly Mock<IAuthService> _mockAuth;
    private readonly Mock<ILocalCache> _mockCache;
    private readonly StorageService _service;

    public StorageServiceTests()
    {
        _mockAuth = new Mock<IAuthService>();
        _mockCache = new Mock<ILocalCache>();
        _service = new StorageService(_mockAuth.Object, _mockCache.Object, Mock.Of<IWeeklyRecapService>());
    }

    [Fact]
    public async Task AddToStorage_WhenNotGoogleAuthenticated_RejectsWrite()
    {
        var movie = new WatchableVisualMedia { Id = 1, Name = "Inception" };
        _mockAuth.Setup(a => a.UserLoggedIn).Returns(false);
        _mockAuth.Setup(a => a.CanWrite).Returns(false);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _service.AddToStorage(StorageService.WatchlistMovie, movie));

        _mockCache.Verify(c => c.SetAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        _mockAuth.Verify(a => a.AddToCollection(It.IsAny<string>(), It.IsAny<WatchableVisualMedia>()), Times.Never);
    }

    [Fact]
    public async Task RemoveFromStorage_WhenNotGoogleAuthenticated_RejectsWrite()
    {
        _mockAuth.Setup(a => a.CanWrite).Returns(false);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _service.RemoveFromStorage(StorageService.WatchlistMovie, new WatchableVisualMedia { Id = 1 }));

        _mockAuth.Verify(a => a.RemoveFromCollection(It.IsAny<string>(), It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task AddToStorage_WhenGoogleAuthenticated_WritesToFirebase()
    {
        _mockAuth.Setup(a => a.CanWrite).Returns(true);
        var movie = new WatchableVisualMedia { Id = 1, Name = "Inception" };

        await _service.AddToStorage(StorageService.WatchlistMovie, movie);

        _mockAuth.Verify(a => a.AddToCollection(StorageService.WatchlistMovie, movie), Times.Once);
        _mockCache.Verify(c => c.SetAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task CreateCustomMediaList_WhenNotGoogleAuthenticated_RejectsWrite()
    {
        _mockAuth.Setup(a => a.CanWrite).Returns(false);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _service.CreateCustomMediaList("Weekend picks"));

        _mockAuth.Verify(a => a.CreateCustomMediaList(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task CreateCustomMediaList_WhenGoogleAuthenticated_TrimsNameAndDescription()
    {
        _mockAuth.Setup(a => a.CanWrite).Returns(true);
        _mockAuth.Setup(a => a.GetCustomMediaLists()).ReturnsAsync(new List<CustomMediaList>());
        _mockAuth.Setup(a => a.CreateCustomMediaList("Weekend picks", "For rainy days"))
            .ReturnsAsync(new CustomMediaList { Name = "Weekend picks", Description = "For rainy days" });

        var result = await _service.CreateCustomMediaList(" Weekend picks ", " For rainy days ");

        Assert.Equal("Weekend picks", result.Name);
        Assert.Equal("For rainy days", result.Description);
        _mockAuth.Verify(a => a.CreateCustomMediaList("Weekend picks", "For rainy days"), Times.Once);
    }

    [Fact]
    public async Task GetCustomMediaListItems_WhenGoogleAuthenticated_LoadsItemsFromFirebase()
    {
        var items = new List<WatchableVisualMedia> { new() { Id = 7, Name = "Arrival" } };
        _mockAuth.Setup(a => a.CanWrite).Returns(true);
        _mockAuth.Setup(a => a.GetDocuments("custom-list-list-123")).ReturnsAsync(items);

        var result = await _service.GetCustomMediaListItems("list-123");

        Assert.Same(items, result);
        _mockAuth.Verify(a => a.GetDocuments("custom-list-list-123"), Times.Once);
    }

    [Fact]
    public async Task GetCustomMediaListItems_WhenNotGoogleAuthenticated_RejectsRead()
    {
        _mockAuth.Setup(a => a.CanWrite).Returns(false);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _service.GetCustomMediaListItems("list-123"));

        _mockAuth.Verify(a => a.GetDocuments(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Init_WhenLoggedOut_LoadsDataFromLocalCache()
    {
        // Arrange
        var cachedData = JsonSerializer.Serialize(new List<WatchableVisualMedia> {
            new WatchableVisualMedia { Id = 99 }
        });
        _mockAuth.Setup(a => a.UserLoggedIn).Returns(false);
        _mockAuth.Setup(a => a.CanWrite).Returns(false);
        _mockCache.Setup(c => c.GetAsync(It.IsAny<string>())).ReturnsAsync(cachedData);

        // Act
        await _service.Init(forceRefresh: true);

        // Assert
        var list = _service.GetWatchlist(MediaType.Movie);
        Assert.Single(list);
        Assert.Equal(99, list.First().Id);
    }

    [Fact]
    public async Task InCollection_WhenLoggedIn_ChecksFirebase()
    {
        // Arrange
        _mockAuth.Setup(a => a.UserLoggedIn).Returns(true);
        _mockAuth.Setup(a => a.CanWrite).Returns(true);
        _mockAuth.Setup(a => a.GetDocuments("test-col"))
                 .ReturnsAsync(new List<WatchableVisualMedia> { new() { Id = 10 } });

        // Act
        var exists = await _service.InCollection("test-col", 10);

        // Assert
        Assert.True(exists);
        _mockAuth.Verify(a => a.GetDocuments("test-col"), Times.Once);
    }

    [Fact]
    public async Task Init_WhenCalledConcurrently_LoadsEachCollectionOnce()
    {
        _mockAuth.Setup(a => a.UserLoggedIn).Returns(false);
        _mockAuth.Setup(a => a.CanWrite).Returns(false);
        _mockCache.Setup(cache => cache.GetAsync(It.IsAny<string>())).ReturnsAsync((string?)null);

        await Task.WhenAll(_service.Init(forceRefresh: true), _service.Init());

        foreach (var collection in new[]
                 {
                     StorageService.WatchlistMovie,
                     StorageService.WatchlistSeries,
                     StorageService.WatchlistSeason,
                     StorageService.WatchlistEpisode,
                     StorageService.HistoryMovie,
                     StorageService.HistorySeries,
                     StorageService.HistorySeason,
                     StorageService.HistoryEpisode,
                     StorageService.FavoritePeople
                 })
        {
            _mockCache.Verify(cache => cache.GetAsync(collection), Times.Once);
        }
    }

    [Fact]
    public async Task InCollection_WhenStorageIsInitialized_UsesLoadedData()
    {
        var cachedData = JsonSerializer.Serialize(new List<WatchableVisualMedia> { new() { Id = 99 } });
        _mockAuth.Setup(a => a.UserLoggedIn).Returns(false);
        _mockAuth.Setup(a => a.CanWrite).Returns(false);
        _mockCache.Setup(cache => cache.GetAsync(It.IsAny<string>())).ReturnsAsync(cachedData);
        await _service.Init(forceRefresh: true);

        var exists = await _service.InCollection(StorageService.WatchlistMovie, 99);

        Assert.True(exists);
        _mockCache.Verify(cache => cache.GetAsync(StorageService.WatchlistMovie), Times.Once);
    }
}
