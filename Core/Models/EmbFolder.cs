using CommunityToolkit.Mvvm.ComponentModel;
using Embarch.Core.Analysis;
using Embarch.Core.Constants;
using System.Collections.ObjectModel;
using System.IO;
using Embarch.Common.Helpers;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using System;

namespace Embarch.Core.Models
{
    /// <summary>
    /// Placeholder folder used to show the expander arrow in TreeView before actual children are loaded.
    /// </summary>
    internal class PlaceholderFolder : EmbFolder
    {
        public PlaceholderFolder() : base()
        {
            CoolName = "Loading...";
        }
    }

    public partial class EmbFolder : ObservableObject
    {
        private readonly object _loadLock = new object();
        private volatile bool _childrenLoaded = false;
        private volatile bool _hasCheckedForChildren = false;

        [ObservableProperty]
        private bool _isExpanded = false;

        [ObservableProperty]
        private bool _isExternal = false;

        public EmbFamily Family { get; set; } = EmbFamily.Other;
        public string Name { get; set; } = "";
        public string CoolName { get; set; } = "";

        /// <summary>
        /// Observable collection of child folders.
        /// For WPF binding stability, modify items using Add/Remove/Clear instead of replacing the entire collection.
        /// </summary>
        public ObservableCollection<EmbFolder> Folders { get; set; } = new ObservableCollection<EmbFolder>();

        /// <summary>
        /// Observable collection of files in this folder.
        /// For WPF binding stability, modify items using Add/Remove/Clear instead of replacing the entire collection.
        /// </summary>
        public ObservableCollection<EmbFile> Files { get; set; } = new ObservableCollection<EmbFile>();

        public EmbFolder() { }

        public EmbFolder(string folder_name, bool loadChildren = false, bool skipPlaceholder = false)
        {
            if (string.IsNullOrWhiteSpace(folder_name))
            {
                throw new ArgumentException("Folder name cannot be null or empty.", nameof(folder_name));
            }

            Name = folder_name;
            CoolName = Path.GetFileName(folder_name);
            Family = GetDefaultFolderType();

            if (loadChildren)
            {
                LoadChildren();
            }
            else
            {
                // Add placeholder to show expander arrow unless explicitly skipped.
                if (!skipPlaceholder)
                    InitializePlaceholder();
            }
        }

        /// <summary>
        /// Adds a placeholder child if the folder might have children.
        /// This makes the TreeView show an expander arrow without loading all children.
        /// </summary>
        private void InitializePlaceholder()
        {
            if (_hasCheckedForChildren)
                return;

            try
            {
                string? folder = Directory.Exists(Name) ? Name : Path.GetDirectoryName(Name);
                if (folder != null && Directory.Exists(folder))
                {
                    // Quick check: does the directory have any items?
                    if (Directory.EnumerateFileSystemEntries(folder).Any())
                    {
                        // Add a placeholder folder to show the expander
                        // Ensure we modify the collection on the UI thread
                        UIThreadHelper.InvokeOnUIThreadIfAvailable(() => Folders.Add(new PlaceholderFolder()));
                    }
                }
                _hasCheckedForChildren = true;
            }
            catch
            {
                // If we can't check, don't add placeholder
                _hasCheckedForChildren = true;
            }
        }

        /// <summary>
        /// Ensure placeholder is present. Public wrapper so callers on UI thread can request placeholder
        /// after the folder has been added to the UI collection.
        /// </summary>
        public void EnsurePlaceholder()
        {
            InitializePlaceholder();
        }

        // Property change handler for IsExpanded - triggers lazy loading
        partial void OnIsExpandedChanged(bool value)
        {
            // Trigger lazy loading when expanded
            if (value && !_childrenLoaded)
            {
                // Run load on a background thread to avoid blocking the UI thread during IO
                _ = LoadChildrenAsync();
            }
        }

        // Lazy load children on demand
        public void LoadChildren()
        {
            if (_childrenLoaded)
                return; // Already loaded

            lock (_loadLock)
            {
                // Double-check inside lock
                if (_childrenLoaded)
                    return;

                Debug.WriteLine($"EmbFolder.LoadChildren START for '{Name}' on Thread {Environment.CurrentManagedThreadId}");

                try
                {
                    string? folder = Directory.Exists(Name) ? Name : Path.GetDirectoryName(Name);
                    if (folder is string str && Directory.Exists(str))
                    {
                        Debug.WriteLine($"EmbFolder.LoadChildren: enumerating directory '{str}'");

                        // Collect directories and files on background thread first
                        var dirList = Directory.EnumerateDirectories(str)
                                               .Select(path => new EmbFolder(path, loadChildren: false, skipPlaceholder: true))
                                               .OrderBy(f => SortOrderConstants.GetFamilySortOrder(f.Family))
                                               .ThenBy(f => f.CoolName, StringComparer.OrdinalIgnoreCase)
                                               .ToList();

                        var fileList = Directory.EnumerateFiles(str)
                                               .Select(path => new EmbFile(path))
                                               .OrderBy(f => SortOrderConstants.GetFileTypeSortOrder(f.Type))
                                               .ThenBy(f => f.Name, StringComparer.OrdinalIgnoreCase)
                                               .ToList();

                        // Now perform collection modifications on the UI thread in batches
                        const int batchSize = 50;

                        UIThreadHelper.InvokeOnUIThreadIfAvailable(() =>
                        {
                            Folders.Clear();
                            Files.Clear();
                        });

                        for (int i = 0; i < dirList.Count; i += batchSize)
                        {
                            var batch = dirList.Skip(i).Take(batchSize).ToList();
                            UIThreadHelper.InvokeOnUIThreadIfAvailable(() =>
                            {
                                foreach (var f in batch)
                                {
                                    Folders.Add(f);
                                    // Ensure expander placeholder is present after adding to UI collection
                                    f.EnsurePlaceholder();
                                }
                            });
                        }

                        for (int i = 0; i < fileList.Count; i += batchSize)
                        {
                            var batch = fileList.Skip(i).Take(batchSize).ToList();
                            UIThreadHelper.InvokeOnUIThreadIfAvailable(() =>
                            {
                                foreach (var fi in batch)
                                    Files.Add(fi);
                            });
                        }

                        // Fire property changed on UI thread so bindings that rely on Children update
                        UIThreadHelper.InvokeOnUIThreadIfAvailable(() => OnPropertyChanged(nameof(Children)));

                        _childrenLoaded = true;
                    }
                }
                catch (UnauthorizedAccessException ex)
                {
                    // Handle permission issues silently - remove placeholder
                    Debug.WriteLine($"EmbFolder.LoadChildren: UnauthorizedAccessException for '{Name}': {ex.Message}");
                    UIThreadHelper.InvokeOnUIThreadIfAvailable(() => Folders.Clear());
                }
                catch (IOException)
                {
                    // Handle I/O errors - remove placeholder
                    Debug.WriteLine($"EmbFolder.LoadChildren: IOException for '{Name}'");
                    UIThreadHelper.InvokeOnUIThreadIfAvailable(() => Folders.Clear());
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"EmbFolder.LoadChildren: Exception for '{Name}': {ex}");
                    // Handle any other file system errors - remove placeholder
                    UIThreadHelper.InvokeOnUIThreadIfAvailable(() => Folders.Clear());
                }
                finally
                {
                    _childrenLoaded = true;
                    Debug.WriteLine($"EmbFolder.LoadChildren DONE for '{Name}'");
                }
            }
        }

        /// <summary>
        /// Determines the sort order for folder families.
        /// Lower numbers appear first in the TreeView.
        /// </summary>
        private static int GetFamilySortOrder(EmbFamily family)
        {
            return SortOrderConstants.GetFamilySortOrder(family);
        }

        /// <summary>
        /// Determines the sort order for file types.
        /// Lower numbers appear first in the TreeView.
        /// Groups related file types together (headers with sources, etc.)
        /// </summary>
        private static int GetFileTypeSortOrder(EmbFileType fileType)
        {
            return SortOrderConstants.GetFileTypeSortOrder(fileType);
        }

        // Async version for WPF binding
        public async Task LoadChildrenAsync()
        {
            if (_childrenLoaded)
                return;

            await Task.Run(() => LoadChildren());
        }

        public IEnumerable<object> Children => Folders.Cast<object>().Concat(Files.Cast<object>());

        public bool IsEquivalentTo(EmbFolder other)
        {
            if (other == null)
                return false;

            bool foldersEqual = Folders.Select(f => f.Name)
                                       .OrderBy(n => n)
                                       .SequenceEqual(other.Folders.Select(f => f.Name).OrderBy(n => n));

            bool filesEqual = Files.Select(f => (f.Name, f.FileType))
                                   .OrderBy(ft => ft)
                                   .SequenceEqual(other.Files.Select(f => (f.Name, f.FileType)).OrderBy(ft => ft));

            return foldersEqual && filesEqual;
        }

        /// <summary>
        /// Determines the folder family type based on the folder name.
        /// Uses centralized constants from FolderFamilyConstants for pattern matching.
        /// Uses whole-word or boundary-based matching to avoid false positives.
        /// </summary>
        private EmbFamily GetDefaultFolderType()
        {
            // Use just the folder name (not the full path) for more accurate matching
            var folderNameOnly = Path.GetFileName(Name) ?? Name;
            var lowerName = folderNameOnly.ToLowerInvariant();

            // Helper function to check if a pattern matches as a whole word or at word boundaries
            bool MatchesPattern(string name, string pattern)
            {
                // Exact match
                if (name == pattern)
                    return true;

                // Pattern at start followed by non-letter (e.g., "app_", "mw-", "drv123")
                if (name.StartsWith(pattern) && name.Length > pattern.Length)
                {
                    char nextChar = name[pattern.Length];
                    if (!char.IsLetter(nextChar))
                        return true;
                }

                // Pattern at end preceded by non-letter (e.g., "_app", "-mw")
                if (name.EndsWith(pattern) && name.Length > pattern.Length)
                {
                    char prevChar = name[name.Length - pattern.Length - 1];
                    if (!char.IsLetter(prevChar))
                        return true;
                }

                // Pattern in middle surrounded by non-letters (e.g., "my_app_name", "usb-mw-stack")
                int index = name.IndexOf(pattern);
                while (index >= 0)
                {
                    bool validPrefix = index == 0 || !char.IsLetter(name[index - 1]);
                    bool validSuffix = (index + pattern.Length >= name.Length) ||
                                      !char.IsLetter(name[index + pattern.Length]);

                    if (validPrefix && validSuffix)
                        return true;

                    index = name.IndexOf(pattern, index + 1);
                }

                return false;
            }

            // Check Middlewares patterns first (more specific)
            if (FolderFamilyConstants.Middlewares.Patterns.Any(pattern => MatchesPattern(lowerName, pattern)))
            {
                return EmbFamily.Middlewares;
            }

            // Check Drivers patterns
            if (FolderFamilyConstants.Drivers.Patterns.Any(pattern => MatchesPattern(lowerName, pattern)))
            {
                return EmbFamily.Drivers;
            }

            // Check Application patterns
            if (FolderFamilyConstants.Application.Patterns.Any(pattern => MatchesPattern(lowerName, pattern)))
            {
                return EmbFamily.Application;
            }

            return EmbFamily.Other;
        }

        public string FolderTypeDisplay => Family.ToString();

        // Eager version (materialized) - for backward compatibility
        public List<EmbFile> GetAllFiles(bool includeSubfolders = true, params EmbFileType[] types)
        {
            return GetAllFilesLazy(includeSubfolders, types).ToList();
        }

        // Lazy version (streaming) - better performance with deferred execution
        public IEnumerable<EmbFile> GetAllFilesLazy(bool includeSubfolders = true, params EmbFileType[] types)
        {
            // Ensure children are loaded
            if (!_childrenLoaded)
                LoadChildren();

            bool filterEnabled = types.Length > 0;
            HashSet<EmbFileType>? allowed = filterEnabled ? new HashSet<EmbFileType>(types) : null;

            // Yield files from current folder
            foreach (var file in Files)
            {
                if (!filterEnabled || (allowed != null && allowed.Contains(file.Type)))
                    yield return file;
            }

            // Recursively yield from subfolders
            if (includeSubfolders)
            {
                foreach (var folder in Folders)
                {
                    // Skip placeholder folders
                    if (folder is PlaceholderFolder)
                        continue;

                    foreach (var file in folder.GetAllFilesLazy(true, types))
                        yield return file;
                }
            }
        }
    }
}