namespace Movieverse.Helpers;

public static class TaskExtensions
{
    public static void FireAndForget(this Task task, Action<Exception>? onException = null)
    {
        task.ContinueWith(t =>
        {
            if (t.IsFaulted && t.Exception != null)
                onException?.Invoke(t.Exception.InnerException ?? t.Exception);
        }, TaskContinuationOptions.OnlyOnFaulted);
    }
}
