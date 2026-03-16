using Movieverse.Models;
using Plugin.Firebase.Auth;
using Plugin.Firebase.Auth.Google; // Extension methods live here
using Plugin.Firebase.Firestore;


namespace Movieverse.Platforms.Android;

public class GoogleAuthService : IGoogleAuthService
{
    FirebaseAuthGoogleImplementation _googleAuth;
    IFirebaseUser _user;
    public GoogleAuthService()
    {
        _googleAuth = new FirebaseAuthGoogleImplementation();
    }

    public bool UserLoggedIn => CrossFirebaseAuth.Current.CurrentUser != null;

    public string UserName => CrossFirebaseAuth.Current.CurrentUser?.DisplayName;

    public string PhotoUrl => CrossFirebaseAuth.Current.CurrentUser?.PhotoUrl;

    public async Task<IFirebaseUser> LoginWithGoogleAsync()
    {
        if (UserLoggedIn)
        {
            return CrossFirebaseAuth.Current.CurrentUser;
        }
        _user = await _googleAuth.SignInWithGoogleAsync();
        return _user;
    }
    public async Task<IFirebaseUser> LoginAsGuestAsync()
    {
        if (UserLoggedIn)
        {
            return CrossFirebaseAuth.Current.CurrentUser;
        }
        _user = await CrossFirebaseAuth.Current.SignInAnonymouslyAsync();
        return _user;
    }

    public async Task LogOutAsync()
    {
        //await _googleAuth.SignOutAsync();
        await CrossFirebaseAuth.Current.SignOutAsync();
    }

    public async Task AddToCollection(string collectionName, WatchableVisualMedia media)
    {
        var uid = CrossFirebaseAuth.Current.CurrentUser?.Uid;

        if (string.IsNullOrEmpty(uid))
        {
            Console.WriteLine("User not authenticated.");
            return;
        }
        try
        {
            await CrossFirebaseFirestore.Current
            .GetCollection("users")
            .GetDocument(uid)
            .GetCollection(collectionName) // This is now a subcollection of the user
            .AddDocumentAsync(media);
        }
        catch (Exception ex)
        {
            throw;
        }
    }

    public async Task RemoveFromCollection(string collectionName, int id)
    {
        // 1. Get the current user's UID
        var uid = CrossFirebaseAuth.Current.CurrentUser?.Uid;

        if (string.IsNullOrEmpty(uid))
        {
            Console.WriteLine("User not authenticated.");
            return;
        }
        //double searchId = (double)id; // Explicitly cast to 64-bit
        var snapshot = await CrossFirebaseFirestore.Current
                .GetCollection("users")
                .GetDocument(uid)
                .GetCollection(collectionName)
            .WhereEqualsTo("id", id)
            .GetDocumentsAsync<WatchableVisualMedia>();

        Console.WriteLine($"[DEBUG] Querying for ID: {id} in {collectionName}");
        Console.WriteLine($"[DEBUG] Documents found: {snapshot.Documents.Count()}");

        foreach (var doc in snapshot.Documents)
        {
            //Console.WriteLine($"[DEBUG] Found Doc ID: {doc.Id}");
            await doc.Reference.DeleteDocumentAsync();
        }
    }
    public async Task<List<WatchableVisualMedia>> GetDocuments(string collectionName)
    {
        var uid = CrossFirebaseAuth.Current.CurrentUser?.Uid;

        if (string.IsNullOrEmpty(uid))
        {
            return new List<WatchableVisualMedia>(); // Return empty list instead of null
        }

        var snapshot = await CrossFirebaseFirestore.Current
                .GetCollection("users")
                .GetDocument(uid)
                .GetCollection(collectionName)
                .GetDocumentsAsync<WatchableVisualMedia>();

        // .Select(d => d.Data) extracts the WatchableVisualMedia object from each document
        return snapshot.Documents.Select(d => d.Data).ToList();
    }

}