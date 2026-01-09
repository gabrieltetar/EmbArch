namespace Embarch.Core.Constants
{
    /// <summary>
    /// Centralized constants for workspace file operations.
    /// Shared across all layers to avoid duplication and maintain single source of truth.
    /// </summary>
    public static class WorkspaceConstants
    {
        /// <summary>
        /// File extension for Embarch workspace files.
        /// </summary>
        public const string WorkspaceFileExtension = ".embarch_wrkspc";

        /// <summary>
        /// Default name for workspace files (without path).
        /// </summary>
        public const string DefaultWorkspaceFileName = "workspace" + WorkspaceFileExtension;

        /// <summary>
        /// Internal identifier used in workspace XML files to verify format.
        /// </summary>
        internal const string WorkspaceIdentifier = "EMBARCH_WRKSPC";

        /// <summary>
        /// Current workspace file format version.
        /// </summary>
        internal const string WorkspaceVersion = "1.0";

        /// <summary>
        /// Temporary file extension for atomic saves.
        /// </summary>
        public const string TempFileExtension = ".tmp";
    }
}
