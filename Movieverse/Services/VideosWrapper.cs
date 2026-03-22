namespace Movieverse.Services;

using Movieverse.Models;
using Plugin.Firebase.Auth;

//public interface IAuthService
//{
//    Task<IFirebaseUser> LoginWithGoogleAsync();
//    Task<IFirebaseUser> LoginAsGuestAsync();
//    Task LogOutAsync();
//    bool UserLoggedIn { get; }
//    string UserName { get; }
//    string PhotoUrl { get; }
//    //Task StoreDataAsync(string data);
//    Task AddToCollection(string collectionName, WatchableVisualMedia media);
//    //Task RemoveFromCollection(string collectionName, WatchableVisualMedia media);
//    Task RemoveFromCollection(string collectionName, int id);
//    Task<List<WatchableVisualMedia>> GetDocuments(string collectionName);
//}


public class VideosWrapper
{
    public int id { get; set; }
    public Video[] results { get; set; }

    public static Func<TMDbLib.Objects.General.Video, bool> FilterTrailerTeasers => v =>
        v.Site == "Youtube"
        && (v.Type.Equals("Teaser", StringComparison.OrdinalIgnoreCase) ||
            v.Type.Equals("Trailer", StringComparison.OrdinalIgnoreCase));
}