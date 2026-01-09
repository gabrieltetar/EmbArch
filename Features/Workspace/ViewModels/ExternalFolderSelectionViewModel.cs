using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Embarch.Common.ViewModels;
using Embarch.Core.Constants;
using Embarch.Core.Models;
using Embarch.Features.Workspace.Models;
using Embarch.Services;
using Microsoft.Extensions.Logging;
using System.Collections.ObjectModel;
using System.IO;

namespace Embarch.Features.Workspace.ViewModels
{
    /// <summary>
    /// ViewModel for managing external folders in the workspace.
    /// Allows adding and removing external folders.
    /// </summary>
    public sealed partial class ExternalFolderSelectionViewModel : ViewModelBase
    {
        private readonly IDialogService _dialogService;
        private readonly ILogger<ExternalFolderSelectionViewModel> _logger;
        private readonly WorkspaceModel _workspace;

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(RemoveFolderCommand))]
        private EmbFolder? _selectedFolder;

        /// <summary>
        /// Observable collection of external folders for UI binding.
        /// </summary>
        public ObservableCollection<EmbFolder> ExternalFolders { get; }

        public ExternalFolderSelectionViewModel(
            WorkspaceModel workspace,
            IDialogService dialogService,
            ILogger<ExternalFolderSelectionViewModel> logger)
        {
            _workspace = workspace ?? throw new ArgumentNullException(nameof(workspace));
            _dialogService = dialogService ?? throw new ArgumentNullException(nameof(dialogService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));

            // Initialize with existing external folders
            ExternalFolders = new ObservableCollection<EmbFolder>(
                workspace.Content?.ExternalFolders ?? []
            );
        }

        /// <summary>
        /// Opens a folder picker dialog and adds the selected folder to the external folders list.
        /// </summary>
        [RelayCommand]
        private async Task AddExternalFolderAsync()
        {
            try
            {
                _logger.LogInformation("Opening folder picker for external folder");

                // Show folder picker dialog (stays on UI thread)
                string? folderPath = await _dialogService.ShowOpenFolderDialogAsync(DialogConstants.SelectExternalFolderTitle);

                if (string.IsNullOrEmpty(folderPath))
                {
                    _logger.LogInformation("Folder selection cancelled");
                    return;
                }

                // Validate folder exists
                if (!Directory.Exists(folderPath))
                {
                    await _dialogService.ShowErrorAsync(DialogConstants.FolderNotExistMessage, DialogConstants.InvalidFolderTitle);
                    return;
                }

                // Check if folder already exists
                if (ExternalFolders.Any(f => f.Name.Equals(folderPath, StringComparison.OrdinalIgnoreCase)))
                {
                    await _dialogService.ShowErrorAsync(DialogConstants.DuplicateFolderMessage, DialogConstants.DuplicateFolderTitle);
                    return;
                }

                // Check if it's the main workspace folder
                var mainFolderPath = Path.GetDirectoryName(_workspace.WorkspacePath);
                if (folderPath.Equals(mainFolderPath, StringComparison.OrdinalIgnoreCase))
                {
                    await _dialogService.ShowErrorAsync(DialogConstants.MainFolderAsExternalMessage, DialogConstants.InvalidFolderTitle);
                    return;
                }

                // Create and add the external folder
                var externalFolder = new EmbFolder(folderPath, loadChildren: true)
                {
                    IsExternal = true
                };

                ExternalFolders.Add(externalFolder);
                _logger.LogInformation("External folder added: {Path}", folderPath);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to add external folder");
                await _dialogService.ShowErrorAsync($"Failed to add external folder: {ex.Message}", DialogConstants.ErrorTitle);
            }
        }

        /// <summary>
        /// Removes the selected external folder from the list.
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanRemoveFolder))]
        private async Task RemoveFolderAsync()
        {
            if (SelectedFolder == null)
                return;

            try
            {
                var folderPath = SelectedFolder.Name;
                _logger.LogInformation("Removing external folder: {Path}", folderPath);

                ExternalFolders.Remove(SelectedFolder);
                SelectedFolder = null;

                _logger.LogInformation("External folder removed successfully: {Path}", folderPath);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to remove external folder: {Path}", SelectedFolder?.Name ?? DialogConstants.UnknownValue);
                await _dialogService.ShowErrorAsync($"Failed to remove external folder: {ex.Message}", DialogConstants.ErrorTitle);
            }
        }

        private bool CanRemoveFolder() => SelectedFolder != null;

        /// <summary>
        /// Applies the changes and updates the workspace model.
        /// </summary>
        public void ApplyChanges()
        {
            if (_workspace.Content == null)
                return;

            // Update workspace external folders
            _workspace.Content.ExternalFolders.Clear();
            foreach (var folder in ExternalFolders)
            {
                _workspace.Content.ExternalFolders.Add(folder);
            }

            // Mark workspace as dirty
            _workspace.MarkDirty();
        }

        protected override void DisposeManagedResources()
        {
            // Clean up managed resources
            // Currently no event subscriptions or managed resources to dispose
            // This pattern ensures consistency and future-proofs the ViewModel
            _logger.LogDebug("ExternalFolderSelectionViewModel disposed");
        }
    }
}
