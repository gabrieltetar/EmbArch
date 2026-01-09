using CommunityToolkit.Mvvm.ComponentModel;
using Embarch.Features.Workspace.Models;

namespace Embarch.Infrastructure
{
    public sealed partial class AppState : ObservableObject
    {
        [ObservableProperty]
        private WorkspaceModel? _currentWorkspace;

        // Public parameterless ctor so DI can create it
        public AppState() { }
    }
}