using OMDbApiNet;
using OMDbApiNet.Model;

namespace Movieverse.Services;

public class OClient
{
    private readonly OmdbClient _omdb = new("975f33e");

    public Item GetItem(string id)
    {
        try
        {
            return _omdb.GetItemById(id);
        }
        catch (Exception)
        {
            return null;
        }
    }
}