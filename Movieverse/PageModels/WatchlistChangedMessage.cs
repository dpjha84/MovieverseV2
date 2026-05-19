using Movieverse.Models;

namespace Movieverse.PageModels;

public record WatchlistChangedMessage(MediaType Type);

public record DismissKeyboardMessage();
public class NavigatingToDetailMessage { }
//public record MainPageChangedMessage();

//public class QuickActionsRequestedMessage
//{
//    public WatchableVisualMedia Item { get; }
//    public QuickActionsRequestedMessage(WatchableVisualMedia item) => Item = item;
//}
