using System;
using System.Collections.ObjectModel;
using System.Linq;
using Embarch.Common.ViewModels;
using Embarch.Core.Models;
using Embarch.Core.Constants;
using Embarch.Core.Analysis;

namespace Embarch.Features.Shared.ViewModels
{
    /// <summary>
    /// Reusable view-model that provides the data and selection state for a folder TreeView.
    /// Extracted from WorkspaceViewModel to allow reuse in other dialogs (e.g. analysis/family selection).
    /// </summary>
    public class FolderTreeViewModel : ViewModelBase
    {
        private object? _selectedItem;
        private EmbFolder? _selectedFolder;

        /// <summary>
        /// Items presented at the TreeView root. May contain mixed objects (EmbFolder and EmbFile).
        /// </summary>
        public ObservableCollection<object> Items { get; } = new ObservableCollection<object>();

        /// <summary>
        /// Currently selected item (can be an EmbFolder or EmbFile).
        /// </summary>
        public object? SelectedItem
        {
            get => _selectedItem;
            set => SetProperty(ref _selectedItem, value);
        }

        /// <summary>
        /// Convenience strongly-typed selected folder (null when a file or nothing is selected).
        /// </summary>
        public EmbFolder? SelectedFolder
        {
            get => _selectedFolder;
            set => SetProperty(ref _selectedFolder, value);
        }

        /// <summary>
        /// Populate the Items collection from an EmbContent (workspace content).
        /// Adds the main workspace folder's children (not the folder itself) and then external folders sorted
        /// by family and name — this mirrors the previous WorkspaceViewModel behaviour.
        /// </summary>
        public void LoadFromContent(EmbContent? content)
        {
            Items.Clear();
            if (content == null) return;

            if (content.MainFolder?.Children != null)
            {
                foreach (var child in content.MainFolder.Children)
                    Items.Add(child);
            }

            if (content.ExternalFolders != null)
            {
                var sortedExternal = content.ExternalFolders
                    .OrderBy(f => SortOrderConstants.GetFamilySortOrder(f.Family))
                    .ThenBy(f => f.CoolName, StringComparer.OrdinalIgnoreCase);

                foreach (var ef in sortedExternal)
                    Items.Add(ef);
            }
        }

        /// <summary>
        /// Populate the Items collection from a specific folder.
        /// If includeRootFolder is true the folder itself is added as the single root item; otherwise the folder's children are added.
        /// </summary>
        public void LoadFromFolder(EmbFolder folder, bool includeRootFolder = false)
        {
            if (folder == null) throw new ArgumentNullException(nameof(folder));

            Items.Clear();
            if (includeRootFolder)
            {
                Items.Add(folder);
            }
            else if (folder.Children != null)
            {
                foreach (var child in folder.Children)
                    Items.Add(child);
            }
        }
    }
}
