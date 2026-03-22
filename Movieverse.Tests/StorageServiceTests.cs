using Moq;
using Movieverse.Caching;
using Movieverse.Models;
using Movieverse.Services;
using System.Text.Json;
using System.Timers;
using Xunit;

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
        _service = new StorageService(_mockAuth.Object, _mockCache.Object);
    }

    [Fact]
    public async Task AddToStorage_WhenLoggedOut_SavesToLocalCache()
    {
        // Arrange
        var movie = new WatchableVisualMedia { Id = 1, Name = "Inception" };
        _mockAuth.Setup(a => a.UserLoggedIn).Returns(false);
        _mockCache.Setup(c => c.GetAsync(StorageService.WatchlistMovie)).ReturnsAsync(string.Empty);

        // Act
        await _service.AddToStorage(StorageService.WatchlistMovie, movie);

        // Assert: Verify LocalCache.Set was called with a JSON string containing the ID
        _mockCache.Verify(c =>
            c.SetAsync(StorageService.WatchlistMovie, It.Is<string>(s => s.Contains("\"Id\":1"))),
            Times.Once);

        // Verify Firebase was NOT called
        _mockAuth.Verify(a => a.AddToCollection(It.IsAny<string>(), It.IsAny<WatchableVisualMedia>()), Times.Never);
    }

    [Fact]
    public async Task Init_WhenLoggedOut_LoadsDataFromLocalCache()
    {
        // Arrange
        var cachedData = JsonSerializer.Serialize(new List<WatchableVisualMedia> {
            new WatchableVisualMedia { Id = 99 }
        });
        _mockAuth.Setup(a => a.UserLoggedIn).Returns(false);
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
        _mockAuth.Setup(a => a.GetDocuments("test-col"))
                 .ReturnsAsync(new List<WatchableVisualMedia> { new() { Id = 10 } });

        // Act
        var exists = await _service.InCollection("test-col", 10);

        // Assert
        Assert.True(exists);
        _mockAuth.Verify(a => a.GetDocuments("test-col"), Times.Once);
    }
}
