using CommunityToolkit.Mvvm.Input;
using Movieverse.Models;

namespace Movieverse.PageModels
{
    public interface IProjectTaskPageModel
    {
        IAsyncRelayCommand<ProjectTask> NavigateToTaskCommand { get; }
        bool IsBusy { get; }
    }
}