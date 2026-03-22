namespace Movieverse.Caching;

public interface ILocalCache
{
    Task<string?> GetAsync(string key);
    Task SetAsync(string key, string value);
}

public class MauiLocalCache : ILocalCache
{
    public Task<string?> GetAsync(string key) => LocalCache.Instance.GetAsync(key);
    public Task SetAsync(string key, string value) => LocalCache.Instance.SetAsync(key, value);
}

public class LocalCache
{
    public static LocalCache Instance { get; } = new();
    private readonly string _cachePath = FileSystem.CacheDirectory;

    public async Task<string?> GetAsync(string key)
    {
        var filePath = Path.Combine(_cachePath, $"{key}.json");
        if (!File.Exists(filePath)) return null;

        try
        {
            // Fully async read offloads the work from the Main Thread
            return await File.ReadAllTextAsync(filePath);
        }
        catch { return null; }
    }

    public async Task SetAsync(string key, string value)
    {
        var filePath = Path.Combine(_cachePath, $"{key}.json");
        try
        {
            await File.WriteAllTextAsync(filePath, value);
        }
        catch { /* Log error */ }
    }
}

