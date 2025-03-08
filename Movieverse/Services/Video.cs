using Movieverse.Models;

namespace Movieverse.Services;

public class Video : IMedia
{
    public string name { get; set; }
    public string key { get; set; }
    public string site { get; set; }
    public string type { get; set; }
    public bool official { get; set; }
    public DateTime published_at { get; set; }
    public string Thumbnail => $"https://i.ytimg.com/vi/{key}/mqdefault.jpg";
}