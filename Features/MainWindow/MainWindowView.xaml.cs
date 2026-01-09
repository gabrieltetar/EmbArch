using Embarch.Features.Workspace.Views.Dialogs;
using Embarch.Services;
using Embarch.Themes;
using System.Windows;

namespace Embarch.Features.MainWindow
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindowView : Window, IDisposable
    {
        private bool _disposed = false;
        private readonly MainWindowViewModel _vm;
        private readonly IDialogService _dialogService;

        public MainWindowView(MainWindowViewModel vm, IDialogService dialogService)
        {
            InitializeComponent();
            _vm = vm ?? throw new ArgumentNullException(nameof(vm)); // Injected via DI
            _dialogService = dialogService ?? throw new ArgumentNullException(nameof(dialogService));
            DataContext = vm; // Window-level DataContext is the MainWindowViewModel which exposes sub-VMs.

            // Subscribe to window closing event to handle unsaved changes
            Closing += MainWindowView_Closing;
        }

        private async void MainWindowView_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
        {
            // Check if workspace has unsaved changes
            if (_vm?.WorkspaceViewModel?.CurrentWorkspace?.IsDirty == true)
            {
                // Cancel the close temporarily while we show the dialog
                e.Cancel = true;

                var workspaceName = System.IO.Path.GetFileNameWithoutExtension(
                    _vm.WorkspaceViewModel.CurrentWorkspace.WorkspacePath) ?? "Untitled";

                var result = await _dialogService.ShowSaveChangesPromptAsync(workspaceName);

                switch (result)
                {
                    case SaveChangesResult.Save:
                        // Save the workspace
                        if (_vm.WorkspaceViewModel.SaveWorkspaceCommand.CanExecute(null))
                        {
                            await _vm.WorkspaceViewModel.SaveWorkspaceCommand.ExecuteAsync(null);
                        }
                        // Now close the window for real
                        Closing -= MainWindowView_Closing; // Unsubscribe to prevent recursion
                        Close();
                        break;

                    case SaveChangesResult.Discard:
                        // User chose to discard changes, close without saving
                        Closing -= MainWindowView_Closing; // Unsubscribe to prevent recursion
                        Close();
                        break;

                    case SaveChangesResult.Cancel:
                        // User cancelled, do nothing (window stays open because e.Cancel = true)
                        break;
                }
            }
            // If no unsaved changes, allow close to proceed normally (e.Cancel remains false)
        }

        private void ShowNewWorkspaceDialog(Action<bool> callback)
        {
            var dialog = new NewWorkspaceDialog { Owner = this };
            bool? result = dialog.ShowDialog();
            callback(result == true && dialog.CreateNewWorkspace);
        }

        private async void Exit_Click(object sender, RoutedEventArgs e)
        {
            // The Closing event handler will take care of the save prompt
            // Just close the window
            Close();
        }

        private void DarkTheme_Click(object sender, RoutedEventArgs e)
        {
            ThemeManager.ApplyTheme(AppTheme.Dark);
        }

        private void LightTheme_Click(object sender, RoutedEventArgs e)
        {
            ThemeManager.ApplyTheme(AppTheme.Light);
        }

        protected override void OnClosed(EventArgs e)
        {
            Dispose();
            base.OnClosed(e);
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (_disposed)
                return;

            if (disposing)
            {
                // Unsubscribe from closing event
                Closing -= MainWindowView_Closing;

                // 1) Dispose the ViewModel to clean up event subscriptions
                _vm?.Dispose();

                // 2) Unsubscribe any event handlers attached to external services:
                //    SomeService.Instance.SomeEvent -= OnSomeEvent;

                // 3) Close any windows owned by this window (if applicable)
                foreach (Window w in OwnedWindows) w.Close();

                // 4) Clear references to help GC; DO NOT Dispose shared singleton services here
                DataContext = null;
                Content = null;
            }

            _disposed = true;
        }
    }
}