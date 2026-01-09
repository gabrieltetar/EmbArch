using Embarch.Core.Analysis;
using Embarch.Core.Models;

namespace Embarch.Core.Constants
{
    /// <summary>
    /// Centralized sort order constants for families and file types.
    /// Ensures consistent sorting across the entire application.
    /// </summary>
    public static class SortOrderConstants
    {
        /// <summary>
        /// Determines the sort order for folder families.
        /// Lower numbers appear first in UI elements (TreeView, etc.).
        /// </summary>
        public static int GetFamilySortOrder(EmbFamily family)
        {
            return family switch
            {
                EmbFamily.Application => 1,   // Application folders first
                EmbFamily.Middlewares => 2,   // Middlewares second
                EmbFamily.Drivers => 3,       // Drivers third
                EmbFamily.Other => 4,         // Other folders last
                _ => 5
            };
        }

        /// <summary>
        /// Determines the sort order for file types.
        /// Lower numbers appear first in UI elements.
        /// Groups related file types together (headers with sources, etc.)
        /// </summary>
        public static int GetFileTypeSortOrder(EmbFileType fileType)
        {
            return fileType switch
            {
                // Source files first
                EmbFileType.SourceC => 1,
                EmbFileType.SourceCPP => 2,

                // Headers after sources
                EmbFileType.HeaderC => 3,
                EmbFileType.HeaderCPP => 4,

                // Startup and low-level code
                EmbFileType.StartupCode => 5,

                // Build-related files
                EmbFileType.Makefile => 6,
                EmbFileType.Linkerscript => 7,

                // Configuration and maps
                EmbFileType.RegisterMemoryMap => 8,

                // Documentation
                EmbFileType.Documentation => 9,

                // Scripts
                EmbFileType.Batch => 10,

                // Workspace files
                EmbFileType.Workspace => 11,

                // Binaries last
                EmbFileType.Binaries => 12,

                // Other/unknown files at the end
                EmbFileType.Other => 13,

                _ => 14
            };
        }
    }
}
