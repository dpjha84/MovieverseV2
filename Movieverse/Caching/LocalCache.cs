namespace Movieverse.Caching;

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