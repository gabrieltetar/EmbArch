using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Embarch.Common.ViewModels;
using Embarch.Core.Analysis;
using Embarch.Core.Constants;
using Embarch.Core.Models;
using Embarch.Features.Graph.Models;
using Embarch.Features.Workspace.Models;
using Embarch.Features.Workspace.Services;
using Embarch.Infrastructure;
using Embarch.Services;
using Microsoft.Extensions.Logging;
using System.Collections.ObjectModel;
using System.ComponentModel;
using Embarch.Features.Shared.ViewModels;
using System.Linq;

namespace Embarch.Features.Workspace.ViewModels
{
    /// <summary>
    /// Message sent when workspace is loaded, created, or changed.
    /// </summary>
    public class WorkspaceChangedMessage
    {
        public WorkspaceModel? Workspace { get; init; }
        public string? WorkspacePath { get; init; }
        public WorkspaceChangeType ChangeType { get; init; }
    }

    public enum WorkspaceChangeType
    {
        Loaded,
        Created,
        Closed,
        Modified,
        Saved,
        Refreshed
    }

    public partial class WorkspaceViewModel : ViewModelBase
    {
        private readonly AppState _appState;
        private readonly IWorkspaceService _workspaceService;
        private readonly IDialogService _dialogService;
        private readonly ILogger<WorkspaceViewModel> _logger;
        private readonly IMessenger _messenger;
        private WorkspaceModel? _previousWorkspace; // Track previous workspace for event cleanup

        // Reusable FolderTreeViewModel to drive the TreeView. Populate from WorkspaceContent.
        public FolderTreeViewModel FolderTree { get; } = new FolderTreeViewModel();

        public WorkspaceViewModel(
            IWorkspaceService workspaceService,
            AppState appState,
            IDialogService dialogService,
            ILogger<WorkspaceViewModel> logger,
            IMessenger messenger)
        {
            _workspaceService = workspaceService ?? throw new ArgumentNullException(nameof(workspaceService));
            _appState = appState ?? throw new ArgumentNullException(nameof(appState));
            _dialogService = dialogService ?? throw new ArgumentNullException(nameof(dialogService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _messenger = messenger ?? throw new ArgumentNullException(nameof(messenger));

            // React to changes to AppState.CurrentWorkspace
            _appState.PropertyChanged += OnAppStatePropertyChanged;

            // Subscribe to current workspace instance if it exists
            if (CurrentWorkspace != null)
            {
                CurrentWorkspace.RequestProcessChangedContent += ShowProcessChangedContentDialogAsync;
                _previousWorkspace = CurrentWorkspace;
            }

            // Initialize graphs from current workspace if available
            if (CurrentWorkspace?.Graphs != null)
                foreach (var graph in CurrentWorkspace.Graphs)
                    Graphs.Add(graph);

            // Populate FolderTree if workspace content available at construction time
            try
            {
                FolderTree.LoadFromContent(WorkspaceContent);
            }
            catch { }
        }

        private void OnAppStatePropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(AppState.CurrentWorkspace))
            {
                // Unsubscribe from old workspace instance to prevent memory leak
                var oldWorkspace = _previousWorkspace;
                if (oldWorkspace != null)
                {
                    oldWorkspace.RequestProcessChangedContent -= ShowProcessChangedContentDialogAsync;
                    oldWorkspace.PropertyChanged -= OnCurrentWorkspacePropertyChanged;
                }

                // Subscribe to new workspace instance
                var newWorkspace = CurrentWorkspace;
                if (newWorkspace != null)
                {
                    newWorkspace.RequestProcessChangedContent += ShowProcessChangedContentDialogAsync;
                    newWorkspace.PropertyChanged += OnCurrentWorkspacePropertyChanged;

                    // Broadcast workspace change via messenger
                    _messenger.Send(new WorkspaceChangedMessage
                    {
                        Workspace = newWorkspace,
                        WorkspacePath = newWorkspace.WorkspacePath,
                        ChangeType = WorkspaceChangeType.Loaded
                    });
                }
                else
                {
                    // Workspace was closed
                    _messenger.Send(new WorkspaceChangedMessage
                    {
                        Workspace = null,
                        WorkspacePath = null,
                        ChangeType = WorkspaceChangeType.Closed
                    });
                }

                _previousWorkspace = newWorkspace;

                OnPropertyChanged(nameof(CurrentWorkspace));
                OnPropertyChanged(nameof(WorkspaceContent));

                // Refresh FolderTree from the (new) workspace content to keep behavior unchanged
                try { FolderTree.LoadFromContent(WorkspaceContent); } catch { }

                OnPropertyChanged(nameof(AllWorkspaceFolders));
                OnPropertyChanged(nameof(WorkspaceFolderGroups));

                // Update observable graph collection
                Graphs.Clear();
                if (CurrentWorkspace?.Graphs != null)
                {
                    foreach (var g in CurrentWorkspace.Graphs)
                        Graphs.Add(g);
                }

                // Notify command states
                SaveWorkspaceCommand.NotifyCanExecuteChanged();
                RefreshWorkspaceCommand.NotifyCanExecuteChanged();
                CloseWorkspaceCommand.NotifyCanExecuteChanged();
                AddExternalFolderCommand.NotifyCanExecuteChanged();
            }
        }

        private void OnCurrentWorkspacePropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(WorkspaceModel.IsDirty))
            {
                // When IsDirty changes, notify the SaveWorkspaceCommand to re-evaluate CanExecute
                SaveWorkspaceCommand.NotifyCanExecuteChanged();
            }
        }

        public WorkspaceModel? CurrentWorkspace => _workspaceService.Current;

        [RelayCommand]
        private async Task OpenWorkspaceAsync()
        {
            try
            {
                // Check if current workspace has unsaved changes before opening a new one
                if (!await PromptToSaveChangesAsync("opening new workspace").ConfigureAwait(false))
                    return; // User cancelled

                string? folderPath = await _dialogService.ShowOpenFolderDialogAsync(DialogConstants.OpenWorkspaceFolderTitle).ConfigureAwait(false);

                if (folderPath == null)
                    return;

                string filePath = System.IO.Path.Combine(folderPath, WorkspaceModel.DefaultWorkspaceFileName);

                await TryLoadWorkspaceAsync(filePath).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to open workspace");
                await _dialogService.ShowErrorAsync($"Failed to open workspace: {ex.Message}", DialogConstants.ErrorTitle).ConfigureAwait(false);
            }
        }

        [RelayCommand(CanExecute = nameof(CanSaveWorkspace))]
        private async Task SaveWorkspaceAsync()
        {
            if (CurrentWorkspace == null)
                return;

            try
            {
                _logger.LogInformation("Saving workspace: {Path}", CurrentWorkspace.WorkspacePath);

                // Save on UI thread to avoid cross-thread access issues with ObservableCollections
                // The actual file I/O is fast enough that we don't need to offload it
                CurrentWorkspace.Save();

                _messenger.Send(new WorkspaceChangedMessage
                {
                    Workspace = CurrentWorkspace,
                    WorkspacePath = CurrentWorkspace.WorkspacePath,
                    ChangeType = WorkspaceChangeType.Saved
                });

                _logger.LogInformation("Workspace saved successfully");

                // Notify command to re-evaluate CanExecute (should become false after save)
                SaveWorkspaceCommand.NotifyCanExecuteChanged();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to save workspace");
                await _dialogService.ShowErrorAsync($"Failed to save workspace: {ex.Message}", DialogConstants.ErrorTitle).ConfigureAwait(false);
            }
        }

        private bool CanSaveWorkspace() => CurrentWorkspace?.IsDirty == true;

        [RelayCommand(CanExecute = nameof(HasWorkspace))]
        private async Task RefreshWorkspaceAsync()
        {
            if (CurrentWorkspace == null)
                return;

            try
            {
                _logger.LogInformation("Refreshing workspace content");
                await Task.Run(() => CurrentWorkspace.RefreshContent()).ConfigureAwait(false);

                _messenger.Send(new WorkspaceChangedMessage
                {
                    Workspace = CurrentWorkspace,
                    WorkspacePath = CurrentWorkspace.WorkspacePath,
                    ChangeType = WorkspaceChangeType.Refreshed
                });

                OnPropertyChanged(nameof(WorkspaceContent));

                // Update FolderTree after refresh
                try { FolderTree.LoadFromContent(WorkspaceContent); } catch { }

                _logger.LogInformation("Workspace refreshed successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to refresh workspace");
                await _dialogService.ShowErrorAsync($"Failed to refresh workspace: {ex.Message}", DialogConstants.ErrorTitle).ConfigureAwait(false);
            }
        }

        [RelayCommand(CanExecute = nameof(HasWorkspace))]
        private async Task CloseWorkspaceAsync()
        {
            if (CurrentWorkspace == null)
                return;

            try
            {
                if (!await PromptToSaveChangesAsync("closing workspace").ConfigureAwait(false))
                    return; // User cancelled

                _logger.LogInformation("Closing workspace: {Path}", CurrentWorkspace.WorkspacePath);
                _appState.CurrentWorkspace = null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error closing workspace");
                await _dialogService.ShowErrorAsync($"Error closing workspace: {ex.Message}", DialogConstants.ErrorTitle).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Prompts the user to save changes if the current workspace is dirty.
        /// Returns true if the operation should continue, false if cancelled.
        /// </summary>
        private async Task<bool> PromptToSaveChangesAsync(string operationContext)
        {
            if (CurrentWorkspace?.IsDirty != true)
                return true; // No unsaved changes, continue

            _logger.LogInformation("Prompting user to save changes before {Operation}", operationContext);

            var workspaceName = System.IO.Path.GetFileNameWithoutExtension(CurrentWorkspace.WorkspacePath) ?? "Untitled";
            var result = await _dialogService.ShowSaveChangesPromptAsync(workspaceName).ConfigureAwait(false);

            switch (result)
            {
                case SaveChangesResult.Save:
                    _logger.LogInformation("User chose to save changes before {Operation}", operationContext);
                    await SaveWorkspaceAsync().ConfigureAwait(false);
                    return true;

                case SaveChangesResult.Discard:
                    _logger.LogInformation("User chose to discard changes");
                    return true;

                case SaveChangesResult.Cancel:
                    _logger.LogInformation("User cancelled {Operation}", operationContext);
                    return false;

                default:
                    _logger.LogWarning("Unexpected save changes result: {Result}", result);
                    return false;
            }
        }

        [RelayCommand(CanExecute = nameof(HasWorkspace))]
        private async Task AddExternalFolderAsync()
        {
            if (CurrentWorkspace == null)
                return;

            try
            {
                _logger.LogInformation("Opening external folder management dialog");

                // Create and show the external folder selection dialog
                bool? result = await _dialogService.ShowExternalFolderSelectionDialogAsync(CurrentWorkspace).ConfigureAwait(false);

                if (result == true)
                {
                    // Refresh UI to reflect changes
                    OnPropertyChanged(nameof(WorkspaceContent));

                    // Refresh FolderTree to reflect external folder changes
                    try { FolderTree.LoadFromContent(WorkspaceContent); } catch { }

                    OnPropertyChanged(nameof(AllWorkspaceFolders));
                    OnPropertyChanged(nameof(WorkspaceFolderGroups));

                    _messenger.Send(new WorkspaceChangedMessage
                    {
                        Workspace = CurrentWorkspace,
                        WorkspacePath = CurrentWorkspace.WorkspacePath,
                        ChangeType = WorkspaceChangeType.Modified
                    });

                    _logger.LogInformation("External folder dialog closed with changes applied");
                }
                else
                {
                    _logger.LogInformation("External folder dialog cancelled");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to manage external folders");
                await _dialogService.ShowErrorAsync($"Failed to manage external folders: {ex.Message}", DialogConstants.ErrorTitle).ConfigureAwait(false);
            }
        }

        private bool HasWorkspace() => CurrentWorkspace != null;

        public async Task TryLoadWorkspaceAsync(string filepath)
        {
            if (!System.IO.File.Exists(filepath))
            {
                _logger.LogInformation("Workspace file not found: {Path}. Prompting to create new workspace", filepath);

                // Ask UI (via injected service) whether to create a new workspace.
                bool shouldCreate = await _dialogService.ShowCreateWorkspaceDialogAsync().ConfigureAwait(false);

                if (shouldCreate)
                {
                    _logger.LogInformation("User chose to create new workspace at: {Path}", filepath);

                    // Let the workspace service create and set AppState.CurrentWorkspace.
                    bool created = await _workspaceService.CreateNewAsync(filepath).ConfigureAwait(false);
                    if (created)
                    {
                        _logger.LogInformation("New workspace created successfully: {Path}", filepath);

                        _messenger.Send(new WorkspaceChangedMessage
                        {
                            Workspace = CurrentWorkspace,
                            WorkspacePath = filepath,
                            ChangeType = WorkspaceChangeType.Created
                        });
                    }
                    else
                    {
                        _logger.LogWarning("Failed to create workspace at: {Path}", filepath);
                    }
                }
                else
                {
                    _logger.LogInformation("User cancelled workspace creation");
                }

                return;
            }

            _logger.LogInformation("Attempting to load workspace from: {Path}", filepath);

            // Do the heavy lifting in the workspace service (off UI thread)
            bool ok = await _workspaceService.TryLoadAsync(filepath).ConfigureAwait(false);

            if (!ok)
            {
                _logger.LogWarning("Failed to load workspace from: {Path}", filepath);
                await _dialogService.ShowErrorAsync("Failed to open workspace.", DialogConstants.ErrorTitle).ConfigureAwait(false);
            }
        }

        public EmbContent? WorkspaceContent => CurrentWorkspace?.Content;

        /// <summary>
        /// Gets all workspace items (main folder contents + external folders) as a flat list for TreeView display.
        /// Shows the contents of the main workspace folder directly, not the folder itself.
        /// Delegates to FolderTree.Items to keep behavior consistent.
        /// </summary>
        public List<object> AllWorkspaceFolders
        {
            get
            {
                // Use FolderTree items if available
                try
                {
                    return FolderTree.Items.Cast<object>().ToList();
                }
                catch
                {
                    // Fallback to original behavior
                }

                var items = new List<object>();

                if (WorkspaceContent == null)
                    return items;

                // Add main workspace folder's CHILDREN (not the folder itself)
                if (WorkspaceContent.MainFolder?.Children != null)
                {
                    items.AddRange(WorkspaceContent.MainFolder.Children);
                }

                // Add all external folders as top-level items (they keep their folder wrapper)
                // Sort them the same way as regular folders: by Family first, then by name
                if (WorkspaceContent.ExternalFolders != null)
                {
                    var sortedExternalFolders = WorkspaceContent.ExternalFolders
                        .OrderBy(f => GetFamilySortOrder(f.Family))
                        .ThenBy(f => f.CoolName, StringComparer.OrdinalIgnoreCase);

                    items.AddRange(sortedExternalFolders);
                }

                return items;
            }
        }

        /// <summary>
        /// Determines the sort order for folder families.
        /// Lower numbers appear first in the TreeView.
        /// Same logic as in EmbFolder.GetFamilySortOrder.
        /// </summary>
        private static int GetFamilySortOrder(EmbFamily family)
        {
            return SortOrderConstants.GetFamilySortOrder(family);
        }

        /// <summary>
        /// Gets the workspace folder groups for display in TreeView.
        /// Separates main workspace folder from external folders.
        /// </summary>
        public List<WorkspaceFolderGroup> WorkspaceFolderGroups
        {
            get
            {
                var groups = new List<WorkspaceFolderGroup>();

                if (WorkspaceContent == null)
                    return groups;

                // Main workspace folder group
                if (WorkspaceContent.MainFolder != null)
                {
                    groups.Add(new WorkspaceFolderGroup
                    {
                        Name = "Workspace",
                        Folders = new List<EmbFolder> { WorkspaceContent.MainFolder }
                    });
                }

                // External folders group (only if there are external folders)
                if (WorkspaceContent.ExternalFolders != null && WorkspaceContent.ExternalFolders.Count > 0)
                {
                    groups.Add(new WorkspaceFolderGroup
                    {
                        Name = "External Folders",
                        Folders = WorkspaceContent.ExternalFolders.ToList()
                    });
                }

                return groups;
            }
        }

        /// <summary>
        /// Handles the async event for showing the process changed content dialog.
        /// Modern async pattern replaces the outdated callback-based approach.
        /// </summary>
        private async Task<bool> ShowProcessChangedContentDialogAsync()
        {
            try
            {
                _logger.LogInformation("Showing process changed content dialog");
                bool result = await _dialogService.ShowProcessChangedContentDialogAsync().ConfigureAwait(false);
                _logger.LogInformation("Process changed content dialog result: {Result}", result);
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to show process changed content dialog");
                return false; // Default to not processing on error
            }
        }

        public ObservableCollection<GraphModel> Graphs { get; } = new();
        public GraphModel? SelectedGraph { get; set; }

        protected override void DisposeManagedResources()
        {
            // Dispose managed resources
            _appState.PropertyChanged -= OnAppStatePropertyChanged;

            // Unsubscribe from workspace instance
            if (_previousWorkspace != null)
            {
                _previousWorkspace.RequestProcessChangedContent -= ShowProcessChangedContentDialogAsync;
                _previousWorkspace.PropertyChanged -= OnCurrentWorkspacePropertyChanged;
            }
        }
    }

    public class WorkspaceFolderGroup
    {
        public string? Name { get; set; }
        public List<EmbFolder>? Folders { get; set; }
    }
}