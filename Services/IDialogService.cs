using Embarch.Features.Workspace.Models;

namespace Embarch.Services
{
    /// <summary>
    /// Result from the analysis configuration dialog.
    /// </summary>
    public record AnalysisConfigurationResult(bool Success, string GraphName, string GraphDescription);

    /// <summary>
    /// Result from the graph configuration dialog.
    /// </summary>
    public record GraphConfigurationResult(bool Success, string GraphName, string GraphDescription, IReadOnlyList<Embarch.Core.Analysis.EmbFunction> SelectedFunctions);

    /// <summary>
    /// Result from the save changes prompt dialog.
    /// </summary>
    public enum SaveChangesResult
    {
        Save,      // User chose to save changes
        Discard,   // User chose to discard changes
        Cancel     // User cancelled the operation
    }

    public interface IDialogService
    {
        /// <summary>
        /// Show the "create new workspace" dialog on the UI thread and return true if user chose to create.
        /// </summary>
        Task<bool> ShowCreateWorkspaceDialogAsync();

        /// <summary>
        /// Show the analysis configuration dialog on the UI thread and return the result with graph metadata if successful.
        /// Updates the Family property of the current workspace folders in AppState.
        /// </summary>
        Task<AnalysisConfigurationResult?> ShowAnalysisConfigurationDialogAsync();

        /// <summary>
        /// Show the graph configuration dialog on the UI thread and return the result with selected functions.
        /// </summary>
        Task<GraphConfigurationResult?> ShowGraphConfigurationDialogAsync();

        /// <summary>
        /// Show an error message dialog on the UI thread.
        /// </summary>
        Task ShowErrorAsync(string message, string title = "Error");

        /// <summary>
        /// Show an open folder dialog on the UI thread and return the selected folder path, or null if cancelled.
        /// </summary>
        Task<string?> ShowOpenFolderDialogAsync(string title);

        /// <summary>
        /// Show an open file dialog on the UI thread and return the selected file path, or null if cancelled.
        /// </summary>
        Task<string?> ShowOpenFileDialogAsync(string title, string filter);

        /// <summary>
        /// Show the process changed content dialog on the UI thread and return true if user chose to process.
        /// </summary>
        Task<bool> ShowProcessChangedContentDialogAsync();

        /// <summary>
        /// Show the external folder selection dialog on the UI thread and return true if changes were applied.
        /// </summary>
        Task<bool?> ShowExternalFolderSelectionDialogAsync(WorkspaceModel workspace);

        /// <summary>
        /// Show the save changes prompt dialog on the UI thread when closing a workspace with unsaved changes.
        /// Legacy method tailored to workspaces; use ShowSaveEntityPromptAsync for generic use.
        /// </summary>
        Task<SaveChangesResult> ShowSaveChangesPromptAsync(string workspaceName);

        /// <summary>
        /// Show a generic save prompt for an entity (workspace, graph, analysis) on the UI thread.
        /// The dialog presents Save / Don't Save / Cancel and returns the user's choice.
        /// </summary>
        Task<SaveChangesResult> ShowSaveEntityPromptAsync(string entityType, string entityName);
    }
}