using CommunityToolkit.Mvvm.Input;
using Embarch.Common.ViewModels;
using Embarch.Features.Analysis.ViewModels;
using Embarch.Features.Entity.ViewModels;
using Embarch.Features.Graph.ViewModels;
using Embarch.Features.Workspace.ViewModels;
using System.Diagnostics;
using System.IO;
using System.Windows;
using Embarch.Infrastructure;
using Embarch.Features.Graph.Services;
using Embarch.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;

namespace Embarch.Features.MainWindow
{
    public sealed partial class MainWindowViewModel : ViewModelBase
    {
        private static readonly string LogDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Embarch",
            "Logs");
        private static readonly string LogFilePath = Path.Combine(LogDirectory, "embarch.log");

        public WorkspaceViewModel WorkspaceViewModel { get; }
        public GraphViewModel GraphViewModel { get; }
        public EntityViewModel EntityViewModel { get; }
        public AnalysisViewModel AnalysisViewModel { get; }

        public MainWindowViewModel(WorkspaceViewModel workspaceViewModel, GraphViewModel graphViewModel, EntityViewModel entityViewModel, AnalysisViewModel analysisViewModel)
        {
            WorkspaceViewModel = workspaceViewModel ?? throw new ArgumentNullException(nameof(workspaceViewModel));
            GraphViewModel = graphViewModel ?? throw new ArgumentNullException(nameof(graphViewModel));
            EntityViewModel = entityViewModel ?? throw new ArgumentNullException(nameof(entityViewModel));
            AnalysisViewModel = analysisViewModel ?? throw new ArgumentNullException(nameof(analysisViewModel));

            // Sync EntityViewModel with GraphViewModel selection
            GraphViewModel.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(GraphViewModel.SelectedGraph))
                {
                    EntityViewModel.SelectedGraph = GraphViewModel.SelectedGraph;
                }
            };
        }

        /// <summary>
        /// Opens the log file in the default text editor.
        /// </summary>
        [RelayCommand]
        private void OpenLogFile()
        {
            try
            {
                if (!File.Exists(LogFilePath))
                {
                    MessageBox.Show(
                        "Log file does not exist yet. No logs have been written.",
                        "Log File Not Found",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                    return;
                }

                // Open the log file with the default application
                Process.Start(new ProcessStartInfo
                {
                    FileName = LogFilePath,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Failed to open log file: {ex.Message}",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Opens the logs folder in Windows Explorer.
        /// </summary>
        [RelayCommand]
        private void OpenLogFolder()
        {
            try
            {
                if (!Directory.Exists(LogDirectory))
                {
                    Directory.CreateDirectory(LogDirectory);
                }

                Process.Start(new ProcessStartInfo
                {
                    FileName = LogDirectory,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Failed to open log folder: {ex.Message}",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Clears the log file after user confirmation.
        /// Note: This will not affect the current logging session as the file is held open.
        /// </summary>
        [RelayCommand]
        private void ClearLogs()
        {
            try
            {
                if (!File.Exists(LogFilePath))
                {
                    MessageBox.Show(
                        "Log file does not exist. Nothing to clear.",
                        "Log File Not Found",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                    return;
                }

                var result = MessageBox.Show(
                    "Are you sure you want to clear all logs?\n\n" +
                    "Note: The current log file is in use by the application. " +
                    "The logs will be cleared when the application restarts.",
                    "Clear Logs",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    // We can't directly delete/clear the file while it's open
                    // Instead, we'll rename it with a timestamp
                    var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                    var archivedPath = Path.Combine(LogDirectory, $"embarch_archived_{timestamp}.log");

                    try
                    {
                        File.Copy(LogFilePath, archivedPath, overwrite: true);

                        MessageBox.Show(
                            $"Current log archived to:\n{Path.GetFileName(archivedPath)}\n\n" +
                            "A new log file will be created automatically.",
                            "Logs Archived",
                            MessageBoxButton.OK,
                            MessageBoxImage.Information);
                    }
                    catch (IOException)
                    {
                        // If we can't archive, just inform the user
                        MessageBox.Show(
                            "The log file is currently in use by the application.\n" +
                            "Logs will be cleared when you restart the application.",
                            "Clear Logs",
                            MessageBoxButton.OK,
                            MessageBoxImage.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Failed to clear logs: {ex.Message}",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Opens an analysis package file and displays it in a new window.
        /// </summary>
        [RelayCommand]
        private async Task OpenAnalysisPackageAsync()
        {
            try
            {
                // Show open file dialog for analysis packages
                var filter = "Analysis package|*.analysis.zip;*.zip|All files|*.*";
                var path = await App.AppHost.Services.GetRequiredService<IDialogService>().ShowOpenFileDialogAsync("Open Analysis Package", filter).ConfigureAwait(true);

                if (string.IsNullOrWhiteSpace(path))
                    return;

                // Load the package index using AnalysisPackageService
                var packageService = App.AppHost.Services.GetRequiredService<IAnalysisPackageService>();
                var logger = App.AppHost.Services.GetRequiredService<ILogger<AnalysisPackageViewModel>>();
                var vm = new AnalysisPackageViewModel(packageService, logger);
                var loaded = await vm.LoadPackageAsync(path).ConfigureAwait(true);

                if (!loaded)
                {
                    MessageBox.Show("Failed to load analysis package.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // Create and show a simple Window hosting AnalysisPackageView
                var view = new Embarch.Features.Analysis.Views.AnalysisPackageView
                {
                    DataContext = vm
                };

                var window = new Window
                {
                    Title = $"Analysis Package - {Path.GetFileName(path)}",
                    Content = view,
                    Width = 900,
                    Height = 600
                };

                window.Show();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to open analysis package: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        protected override void DisposeManagedResources()
        {
            // Dispose child ViewModels to ensure proper cleanup
            WorkspaceViewModel?.Dispose();
            GraphViewModel?.Dispose();
            EntityViewModel?.Dispose();
        }
    }
}
