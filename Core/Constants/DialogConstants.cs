namespace Embarch.Core.Constants
{
    /// <summary>
    /// Centralized constants for dialog titles and messages to ensure consistency across the application.
    /// </summary>
    public static class DialogConstants
    {
        // Dialog Titles
        public const string ErrorTitle = "Error";
        public const string WarningTitle = "Warning";
        public const string InformationTitle = "Information";
        public const string ConfirmationTitle = "Confirmation";

        // Folder Selection Dialogs
        public const string SelectExternalFolderTitle = "Select External Folder";
        public const string OpenWorkspaceFolderTitle = "Open Workspace Folder";

        // Error Messages
        public const string FolderNotExistMessage = "The selected folder does not exist.";
        public const string DuplicateFolderMessage = "This folder is already in the external folders list.";
        public const string MainFolderAsExternalMessage = "The main workspace folder cannot be added as an external folder.";

        // Titles for specific dialogs
        public const string InvalidFolderTitle = "Invalid Folder";
        public const string DuplicateFolderTitle = "Duplicate Folder";

        // Common placeholders
        public const string UnknownValue = "Unknown";
    }
}
