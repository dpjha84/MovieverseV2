using Movieverse.Models;
using Plugin.Firebase.Auth;
using Plugin.Firebase.Auth.Google; // Extension methods live here
using Plugin.Firebase.Firestore;


namespace Movieverse.Platforms.Android;

public class GoogleAuthService : IAuthService
{
    FirebaseAuthGoogleImplementation _googleAuth;
    IFirebaseUser _user;
    public GoogleAuthService()
    {
        _googleAuth = new FirebaseAuthGoogleImplementation();
    }

    public bool UserLoggedIn => CrossFirebaseAuth.Current.CurrentUser != null;
    public bool CanWrite => CrossFirebaseAuth.Current.CurrentUser is { IsAnonymous: false };

    public string UserName => CrossFirebaseAuth.Current.CurrentUser?.DisplayName;

    public string PhotoUrl => CrossFirebaseAuth.Current.CurrentUser?.PhotoUrl;

    public async Task<IFirebaseUser> LoginWithGoogleAsync()
    {
        if (CanWrite)
            return CrossFirebaseAuth.Current.CurrentUser;

        if (UserLoggedIn)
            await CrossFirebaseAuth.Current.SignOutAsync();

        _user = await _googleAuth.SignInWithGoogleAsync();
        return _user;
    }
    public async Task<IFirebaseUser> LoginAsGuestAsync()
    {
        if (CanWrite)
            return CrossFirebaseAuth.Current.CurrentUser;

        if (UserLoggedIn)
            return CrossFirebaseAuth.Current.CurrentUser;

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
        EnsureGoogleAccount();
        var uid = CrossFirebaseAuth.Current.CurrentUser?.Uid;

        if (string.IsNullOrEmpty(uid))
            throw new InvalidOperationException("The authenticated Google account has no user ID.");

        await CrossFirebaseFirestore.Current
            .GetCollection("users")
            .GetDocument(uid)
            .GetCollection(collectionName) // This is now a subcollection of the user
            .AddDocumentAsync(media);
    }

    public async Task RemoveFromCollection(string collectionName, int id)
    {
        EnsureGoogleAccount();
        // 1. Get the current user's UID
        var uid = CrossFirebaseAuth.Current.CurrentUser?.Uid;

        if (string.IsNullOrEmpty(uid))
            throw new InvalidOperationException("The authenticated Google account has no user ID.");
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

    public async Task<List<CustomMediaList>> GetCustomMediaLists()
    {
        EnsureGoogleAccount();
        var lists = await GetUserCollection("custom-media-lists").GetDocumentsAsync<CustomMediaList>();
        return lists.Documents
            .Select(document => new CustomMediaList
            {
                Id = document.Reference.Id,
                Name = document.Data.Name,
                Description = document.Data.Description
            })
            .OrderBy(list => list.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    public async Task<CustomMediaList> CreateCustomMediaList(string name, string description)
    {
        EnsureGoogleAccount();
        var list = new CustomMediaList { Name = name, Description = description };
        var document = GetUserCollection("custom-media-lists").CreateDocument();
        await document.SetDataAsync(list);
        list.Id = document.Id;
        return list;
    }

    public async Task AddToCustomMediaList(string listId, WatchableVisualMedia media)
    {
        EnsureGoogleAccount();
        var collection = GetUserCollection($"custom-list-{listId}");
        var existing = await collection
            .WhereEqualsTo("id", media.Id)
            .GetDocumentsAsync<WatchableVisualMedia>();

        if (!existing.Documents.Any())
            await collection.AddDocumentAsync(media);
    }

    public async Task RemoveFromCustomMediaList(string listId, int mediaId)
    {
        EnsureGoogleAccount();
        var existing = await GetUserCollection($"custom-list-{listId}")
            .WhereEqualsTo("id", mediaId)
            .GetDocumentsAsync<WatchableVisualMedia>();

        foreach (var document in existing.Documents)
            await document.Reference.DeleteDocumentAsync();
    }

    private Plugin.Firebase.Firestore.ICollectionReference GetUserCollection(string collectionName)
    {
        var uid = CrossFirebaseAuth.Current.CurrentUser?.Uid;
        if (string.IsNullOrEmpty(uid))
            throw new InvalidOperationException("The authenticated account has no user ID.");

        return CrossFirebaseFirestore.Current
            .GetCollection("users")
            .GetDocument(uid)
            .GetCollection(collectionName);
    }

    private void EnsureGoogleAccount()
    {
        if (!CanWrite)
            throw new UnauthorizedAccessException("Log in to manage your watchlist, history, favorites, and custom lists.");
    }
}