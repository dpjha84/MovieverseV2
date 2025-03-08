namespace Movieverse.Caching;

public class CacheItem<T>
{
    public required T Data;
    public DateTime TimeAdded;
}