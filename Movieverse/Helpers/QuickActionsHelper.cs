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
    public static ICommand ShowQuickActionsCommand { get; set; }
    public static ICommand WatchOnCommand { get; set; }
    public static ICommand GoToDetailsCommand { get; set; }
}
