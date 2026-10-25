using Movieverse.Models;
using Plugin.Firebase.Auth;

namespace Movieverse.Services;

public interface IAuthService
{
    Task<IFirebaseUser> LoginWithGoogleAsync();
    Task<IFirebaseUser> LoginAsGuestAsync();
    Task LogOutAsync();
    bool UserLoggedIn { get; }
    bool CanWrite { get; }
    string UserName { get; }
    string PhotoUrl { get; }
    //Task StoreDataAsync(string data);
    Task AddToCollection(string collectionName, WatchableVisualMedia media);
    //Task RemoveFromCollection(string collectionName, WatchableVisualMedia media);
    Task RemoveFromCollection(string collectionName, int id);
    Task<List<WatchableVisualMedia>> GetDocuments(string collectionName);
    Task<List<CustomMediaList>> GetCustomMediaLists();
    Task<CustomMediaList> CreateCustomMediaList(string name, string description);
    Task AddToCustomMediaList(string listId, WatchableVisualMedia media);
    Task RemoveFromCustomMediaList(string listId, int mediaId);
}

//public class FirebaseAuthService : IAuthService
//{
//    public bool IsUserLoggedIn()
//        => CrossFirebaseAuth.Current.CurrentUser != null;

//    public string? GetCurrentUserId()
//        => CrossFirebaseAuth.Current.CurrentUser?.Uid;

//    public async Task Logout()
//        => await CrossFirebaseAuth.Current.SignOutAsync();
//}
