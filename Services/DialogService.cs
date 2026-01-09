using Embarch.Common.Helpers;
using Embarch.Core.Models;
using Embarch.Features.Analysis.Views;
using Embarch.Features.Analysis.ViewModels;
using Embarch.Features.Graph.Models;
using Embarch.Features.Workspace.Models;
using Embarch.Features.Workspace.ViewModels;
using Embarch.Features.Workspace.Views.Dialogs;
using Embarch.Features.Workspace.Views.ExternalFolderSelection;
using Embarch.Infrastructure;
using Embarch.Views.Dialogs;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;
using System.Windows;
using System;
using Embarch.Features.Graph.GraphConfiguration.ViewModels;
using Embarch.Features.Graph.GraphConfiguration;
using System.Linq;

namespace Embarch.Services
{
    public sealed class DialogService : IDialogService
    {
        private readonly AppState _app_state;
        private readonly ILoggerFactory _loggerFactory;
        private readonly IServiceProvider _serviceProvider;

        public DialogService(AppState appState, ILoggerFactory loggerFactory, IServiceProvider serviceProvider)
        {
            _app_state = appState ?? throw new ArgumentNullException(nameof(appState));
            _loggerFactory = loggerFactory ?? throw new ArgumentNullException(nameof(loggerFactory));
            _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        }

        public Task<bool> ShowCreateWorkspaceDialogAsync()
        {
            return UIThreadHelper.InvokeOnUIThreadAsync(() =>
            {
                var dialog = new NewWorkspaceDialog { Owner = Application.Current.MainWindow };
                bool? result = dialog.ShowDialog();
                return result == true && dialog.CreateNewWorkspace;
            });
        }

        public Task<AnalysisConfigurationResult?> ShowAnalysisConfigurationDialogAsync()
        {
            return UIThreadHelper.InvokeOnUIThreadAsync(() =>
            {
                if (_app_state.CurrentWorkspace?.Content?.MainFolder == null)
                {
                    return null;
                }

                // Ensure the MainFolder's children are loaded
                var mainFolder = _app_state.CurrentWorkspace.Content.MainFolder;
                if (mainFolder.Folders.Count == 0)
                {
                    mainFolder.LoadChildren();
                }

                // Combine folders INSIDE the workspace folder with external folders
                var foldersToSelect = new List<EmbFolder>();
                foldersToSelect.AddRange(mainFolder.Folders ?? Enumerable.Empty<EmbFolder>());
                if (_app_state.CurrentWorkspace.Content.ExternalFolders != null)
                    foldersToSelect.AddRange(_app_state.CurrentWorkspace.Content.ExternalFolders);

                // Log runtime information to help diagnose empty tree issues
                var dsLogger = _loggerFactory.CreateLogger<DialogService>();
                dsLogger.LogDebug("ShowAnalysisConfigurationDialogAsync: foldersToSelect count = {Count}", foldersToSelect.Count);
                if (foldersToSelect.Count > 0)
                {
                    var sample = string.Join(", ", foldersToSelect.Select(f => f.CoolName).Take(10));
                    dsLogger.LogDebug("ShowAnalysisConfigurationDialogAsync: sample folders = {Names}", sample);
                }

                if (foldersToSelect.Count == 0)
                {
                    MessageBox.Show(
                        "The workspace contains no folders to assign family types to.",
                        "No Folders Found",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                    return null;
                }

                // Generate default analysis name based on existing graphs
                var defaultName = GenerateDefaultGraphName(_app_state.CurrentWorkspace.Graphs);

                // Resolve a transient AnalysisConfigurationViewModel from DI and populate it
                AnalysisConfigurationViewModel viewModel;
                try
                {
                    viewModel = _serviceProvider.GetRequiredService<AnalysisConfigurationViewModel>();
                }
                catch (Exception ex)
                {
                    var logger = _loggerFactory.CreateLogger<DialogService>();
                    logger.LogError(ex, "Failed to resolve AnalysisConfigurationViewModel from DI");
                    MessageBox.Show("Unable to open Analysis Configuration dialog (internal error).", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    return null;
                }

                // Populate folders
                viewModel.Folders.Clear();
                foreach (var folder in foldersToSelect)
                {
                    viewModel.Folders.Add(folder);
                }

                // Set default name
                viewModel.AnalysisName = defaultName;

                dsLogger.LogDebug("AnalysisConfigurationViewModel populated: viewModel.Folders count = {Count}", viewModel.Folders.Count);

                var dialog = new AnalysisConfigurationView
                {
                    Owner = Application.Current.MainWindow,
                    DataContext = viewModel
                };

                bool? result = dialog.ShowDialog();

                if (result == true && dialog.DataContext is AnalysisConfigurationViewModel vm)
                {
                    return new AnalysisConfigurationResult(
                        Success: true,
                        GraphName: vm.AnalysisName,
                        GraphDescription: vm.AnalysisDescription
                    );
                }

                return null;
            });
        }

        public Task<GraphConfigurationResult?> ShowGraphConfigurationDialogAsync()
        {
            return UIThreadHelper.InvokeOnUIThreadAsync(() =>
            {
                // Create ViewModel via DI so consumers can inject loggers etc if needed
                var vm = _serviceProvider.GetService<GraphConfigurationViewModel>() ?? new GraphConfigurationViewModel();

                var dialog = new GraphConfigurationView
                {
                    Owner = Application.Current.MainWindow,
                    DataContext = vm
                };

                var res = dialog.ShowDialog();

                if (res == true)
                {
                    return new GraphConfigurationResult(
                        Success: true,
                        GraphName: vm.GraphName,
                        GraphDescription: vm.GraphDescription,
                        SelectedFunctions: vm.SelectedFunctions
                    );
                }

                return null;
            });
        }

        /// <summary>
        /// Generates a default graph name based on existing graphs.
        /// Returns "Graph 1", "Graph 2", etc., finding the next available number.
        /// </summary>
        private static string GenerateDefaultGraphName(List<GraphModel> existingGraphs)
        {
            if (existingGraphs == null || existingGraphs.Count == 0)
            {
                return "Graph 1";
            }

            // Find all existing graph names that follow the "Graph N" pattern
            var existingNumbers = new HashSet<int>();
            foreach (var graph in existingGraphs)
            {
                var name = graph.Metadata.Name;
                if (!string.IsNullOrWhiteSpace(name) && name.StartsWith("Graph ", StringComparison.OrdinalIgnoreCase))
                {
                    var numberPart = name.Substring(6).Trim();
                    if (int.TryParse(numberPart, out var number))
                    {
                        existingNumbers.Add(number);
                    }
                }
            }

            // Find the next available number
            var nextNumber = 1;
            while (existingNumbers.Contains(nextNumber))
            {
                nextNumber++;
            }

            return $"Graph {nextNumber}";
        }

        public Task ShowErrorAsync(string message, string title = "Error")
        {
            return UIThreadHelper.InvokeOnUIThreadAsync(() =>
            {
                MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Error);
                return Task.CompletedTask;
            });
        }

        public Task<string?> ShowOpenFolderDialogAsync(string title)
        {
            return UIThreadHelper.InvokeOnUIThreadAsync(() =>
            {
                var dialog = new OpenFolderDialog
                {
                    Title = title
                };

                return dialog.ShowDialog() == true ? dialog.FolderName : null;
            });
        }

        public Task<string?> ShowOpenFileDialogAsync(string title, string filter)
        {
            return UIThreadHelper.InvokeOnUIThreadAsync(() =>
            {
                var dialog = new Microsoft.Win32.OpenFileDialog
                {
                    Title = title,
                    Filter = filter
                };

                return dialog.ShowDialog() == true ? dialog.FileName : null;
            });
        }

        public Task<bool> ShowProcessChangedContentDialogAsync()
        {
            return UIThreadHelper.InvokeOnUIThreadAsync(() =>
            {
                var dialog = new ProcessChangedContentDialog
                {
                    Owner = Application.Current.MainWindow
                };

                bool? result = dialog.ShowDialog();
                return result == true && dialog.ProcessContent;
            });
        }

        public Task<bool?> ShowExternalFolderSelectionDialogAsync(WorkspaceModel workspace)
        {
            return UIThreadHelper.InvokeOnUIThreadAsync(() =>
            {
                var logger = _loggerFactory.CreateLogger<ExternalFolderSelectionViewModel>();
                var viewModel = new ExternalFolderSelectionViewModel(workspace, this, logger);

                var dialog = new ExternalFolderSelectionView
                {
                    Owner = Application.Current.MainWindow,
                    DataContext = viewModel
                };

                bool? result = dialog.ShowDialog();
                return result == true && dialog.ChangesApplied ? true : (bool?)false;
            });
        }

        public Task<SaveChangesResult> ShowSaveChangesPromptAsync(string workspaceName)
        {
            // Delegate to generic entity prompt for backwards compatibility
            return ShowSaveEntityPromptAsync("Workspace", workspaceName);
        }

        public Task<SaveChangesResult> ShowSaveEntityPromptAsync(string entityType, string entityName)
        {
            return UIThreadHelper.InvokeOnUIThreadAsync(() =>
            {
                // Reuse the existing SaveChangesDialog UI. Provide a composed name like "Workspace: MyWorkspace" or "Analysis: Alpha"
                var composed = string.IsNullOrWhiteSpace(entityType) ? entityName : $"{entityType}: {entityName}";
                var dialog = new SaveChangesDialog(composed)
                {
                    Owner = Application.Current.MainWindow
                };

                dialog.ShowDialog();
                return dialog.Result;
            });
        }
    }
}