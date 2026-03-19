namespace Movieverse.Caching;

public class MauiLocalCache : ILocalCache
{
    public string Get(string key) => Movieverse.Caching.LocalCache.Instance.Get(key);
    public void Set(string key, string value) => Movieverse.Caching.LocalCache.Instance.Set(key, value);
}

public class LocalCache
{
    public static LocalCache Instance { get; } = new();

    public string Get(string key)
    {
        return Preferences.Default.Get(key, default(string));
    }


    public void Set(string key, string value)
    {
        Preferences.Default.Set(key, value);
    }
}