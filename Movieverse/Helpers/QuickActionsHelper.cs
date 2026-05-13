using CommunityToolkit.Mvvm.Messaging;
using Movieverse.Models;
using System.Windows.Input;

namespace Movieverse.Helpers;

//public static class QuickActionsHelper
//{
//    public static void RequestQuickActions(WatchableVisualMedia item)
//    {
//        WeakReferenceMessenger.Default
//            .Send(new QuickActionsRequestedMessage(item));
//    }
//}

public static class TemplateCommands
{
    private static string _activePageKey;

    public static void Register(string pageKey, ICommand showQuickActions, ICommand watchOn = null)
    {
        _activePageKey = pageKey;
        ShowQuickActionsCommand = showQuickActions;
        WatchOnCommand = watchOn;
    }

    public static ICommand ShowQuickActionsCommand { get; set; }
    public static ICommand WatchOnCommand { get; set; }
}
