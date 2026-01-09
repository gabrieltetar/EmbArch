using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Embarch.Common.ViewModels;
using Embarch.Core.Analysis;
using Embarch.Core.Models;
using Microsoft.Extensions.Logging;
using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;
using System.Windows;
using System;
using System.Linq;
using System.Collections.Generic;
using Embarch.Common.Helpers;
using Embarch.Features.Shared.ViewModels;
using System.ComponentModel;

namespace Embarch.Features.Analysis.ViewModels
{
    /// <summary>
    /// ViewModel for the Analysis Configuration dialog.
    /// Allows users to assign family types to folders, configure analysis metadata, and set parser options.
    /// </summary>
    public sealed partial class AnalysisConfigurationViewModel : ValidatingViewModelBase
    {
        private readonly ILogger<AnalysisConfigurationViewModel>? _logger;

        #region Analysis Metadata Properties

        [ObservableProperty]
        [Required(ErrorMessage = "Analysis name is required")]
        [MinLength(3, ErrorMessage = "Analysis name must be at least 3 characters")]
        [MaxLength(100, ErrorMessage = "Analysis name must not exceed 100 characters")]
        [NotifyDataErrorInfo]
        [NotifyCanExecuteChangedFor(nameof(OkCommand))]
        private string _analysisName = "";

        [ObservableProperty]
        [MaxLength(500, ErrorMessage = "Description must not exceed 500 characters")]
        [NotifyDataErrorInfo]
        [NotifyCanExecuteChangedFor(nameof(OkCommand))]
        private string _analysisDescription = "";

        #endregion

        #region Folder Family Properties

        public ObservableCollection<EmbFolder> Folders { get; set; } = new();

        public EmbFamily[] FolderTypeDisplayOptions { get; } = new[]
        {
            EmbFamily.Application,
            EmbFamily.Middlewares,
            EmbFamily.Drivers,
            EmbFamily.Other
        };

        // Expose a reusable FolderTreeViewModel so the view can bind directly to it
        public FolderTreeViewModel FolderTree { get; } = new FolderTreeViewModel();

        // Selected folder (set from view). Not using source generator here to avoid partial/generation timing issues.
        private EmbFolder _selectedFolder;
        public EmbFolder SelectedFolder
        {
            get => _selectedFolder;
            set
            {
                if (_selectedFolder != value)
                {
                    _selectedFolder = value;
                    OnPropertyChanged(nameof(SelectedFolder));
                    OnPropertyChanged(nameof(SelectedFolderFamily));

                    // keep FolderTree selection in sync
                    try
                    {
                        if (FolderTree.SelectedFolder != value)
                            FolderTree.SelectedFolder = value;
                    }
                    catch { }
                }
            }
        }

        // Expose the raw selected item from the tree for scenarios where view needs it.
        private object _selectedItem;
        public object SelectedItem
        {
            get => _selectedItem;
            set
            {
                if (_selectedItem != value)
                {
                    _selectedItem = value;
                    OnPropertyChanged(nameof(SelectedItem));

                    // keep FolderTree selection in sync
                    try
                    {
                        if (FolderTree.SelectedItem != value)
                            FolderTree.SelectedItem = value;
                    }
                    catch { }
                }
            }
        }

        // Two-way binding for right-hand selector
        public EmbFamily SelectedFolderFamily
        {
            get => SelectedFolder?.Family ?? EmbFamily.Other;
            set
            {
                if (SelectedFolder == null)
                    return;

                if (SelectedFolder.Family != value)
                {
                    SelectedFolder.Family = value;
                    OnPropertyChanged(nameof(SelectedFolderFamily));
                }
            }
        }

        #endregion

        #region Parser Options Properties

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(UseRegex))]
        private bool _useCppAst = true;

        public bool UseRegex
        {
            get => !UseCppAst;
            set => UseCppAst = !value;
        }

        [ObservableProperty]
        private bool _parseMacros = true;

        [ObservableProperty]
        private bool _parseComments = false;

        [ObservableProperty]
        private string _includeDirectoriesText = "";

        [ObservableProperty]
        private string _definesText = "";

        public FunctionParserOptions GetParserOptions()
        {
            var options = new FunctionParserOptions
            {
                UseCppAst = UseCppAst,
                ParseMacros = ParseMacros,
                ParseComments = ParseComments
            };

            if (!string.IsNullOrWhiteSpace(IncludeDirectoriesText))
            {
                var includes = IncludeDirectoriesText
                    .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(s => s.Trim())
                    .Where(s => !string.IsNullOrWhiteSpace(s));

                foreach (var include in includes)
                {
                    options.IncludeDirectories.Add(include);
                }
            }

            if (!string.IsNullOrWhiteSpace(DefinesText))
            {
                var defines = DefinesText
                    .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(s => s.Trim())
                    .Where(s => !string.IsNullOrWhiteSpace(s));

                foreach (var define in defines)
                {
                    options.Defines.Add(define);
                }
            }

            return options;
        }

        public void SetParserOptions(FunctionParserOptions options)
        {
            UseCppAst = options.UseCppAst;
            ParseMacros = options.ParseMacros;
            ParseComments = options.ParseComments;

            IncludeDirectoriesText = string.Join(Environment.NewLine, options.IncludeDirectories);
            DefinesText = string.Join(Environment.NewLine, options.Defines);
        }

        #endregion

        #region Constructors

        public AnalysisConfigurationViewModel(IEnumerable<EmbFolder> folders, ILogger<AnalysisConfigurationViewModel>? logger = null)
            : this(folders, defaultAnalysisName: null, logger)
        {
        }

        public AnalysisConfigurationViewModel(IEnumerable<EmbFolder> folders, string? defaultAnalysisName, ILogger<AnalysisConfigurationViewModel>? logger = null)
        {
            _logger = logger;

            foreach (var folder in folders)
            {
                Folders.Add(folder);

                // Ensure UI placeholder exists so the TreeView shows the expander arrow and can load children on demand.
                try
                {
                    UIThreadHelper.InvokeOnUIThreadIfAvailable(() => folder.EnsurePlaceholder());
                }
                catch
                {
                    // Swallow any exceptions here to avoid breaking dialog construction.
                }
            }

            // Populate the reusable FolderTreeViewModel with the same items
            try
            {
                foreach (var folder in Folders)
                    FolderTree.Items.Add(folder);

                // Keep selection in sync between FolderTree and this viewmodel
                FolderTree.PropertyChanged += FolderTree_PropertyChanged;
            }
            catch { }

            if (!string.IsNullOrWhiteSpace(defaultAnalysisName))
            {
                AnalysisName = defaultAnalysisName;
                _logger?.LogDebug("AnalysisConfigurationViewModel initialized with default name: {Name}", defaultAnalysisName);
            }

            var currentOptions = EmbFunction.GetParserOptions();
            SetParserOptions(currentOptions);

            _logger?.LogDebug("AnalysisConfigurationViewModel initialized with {Count} folders", Folders.Count);
        }

        private void FolderTree_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(FolderTree.SelectedFolder))
            {
                try
                {
                    var sf = FolderTree.SelectedFolder;
                    if (sf != null && !ReferenceEquals(sf, SelectedFolder))
                    {
                        SelectedFolder = sf;
                    }
                }
                catch { }
            }
            else if (e.PropertyName == nameof(FolderTree.SelectedItem))
            {
                try
                {
                    var si = FolderTree.SelectedItem;
                    if (si != null && !ReferenceEquals(si, SelectedItem))
                    {
                        SelectedItem = si;
                    }
                }
                catch { }
            }
        }

        #endregion

        #region Commands

        [RelayCommand(CanExecute = nameof(CanOk))]
        private void Ok(Window? window)
        {
            try
            {
                _logger?.LogInformation("Validating analysis configuration dialog input");

                ValidateAllProperties();

                if (HasErrors)
                {
                    var errors = string.Join(Environment.NewLine, GetErrors().Select(e => e.ErrorMessage));
                    _logger?.LogWarning("Validation failed: {Errors}", errors);
                    MessageBox.Show(errors, "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (!ValidateFolderFamilies(out var error))
                {
                    _logger?.LogWarning("Folder family validation failed: {Error}", error);
                    MessageBox.Show(error, "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var parserOptions = GetParserOptions();
                EmbFunction.SetParserOptions(parserOptions);

                _logger?.LogInformation("Analysis configuration validation successful. Analysis: {Name}, Parser: {Parser}",
                    AnalysisName, parserOptions.UseCppAst ? "CppAst" : "Regex");

                if (window != null)
                    window.DialogResult = true;
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Unexpected error in analysis configuration dialog");
                MessageBox.Show($"An unexpected error occurred: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private bool CanOk() => !string.IsNullOrWhiteSpace(AnalysisName) && !HasErrors;

        [RelayCommand]
        private void Cancel(Window? window)
        {
            _logger?.LogDebug("Analysis configuration dialog cancelled");
            if (window != null)
                window.DialogResult = false;
        }

        [RelayCommand]
        private void ApplyEmbeddedDefaults()
        {
            var options = FunctionParserOptions.CreateEmbeddedDefaults();
            SetParserOptions(options);
            _logger?.LogDebug("Applied embedded systems default parser options");
            MessageBox.Show("Embedded systems defaults applied:\n\n" +
                          "? CppAst parser enabled\n" +
                          "? Macros parsing enabled\n" +
                          "? Common ARM defines added",
                          "Defaults Applied",
                          MessageBoxButton.OK,
                          MessageBoxImage.Information);
        }

        [RelayCommand]
        private void ApplyRegexMode()
        {
            var options = FunctionParserOptions.CreateRegexMode();
            SetParserOptions(options);
            _logger?.LogDebug("Applied regex mode parser options");
            MessageBox.Show("Regex mode applied for simple C projects.",
                          "Regex Mode",
                          MessageBoxButton.OK,
                          MessageBoxImage.Information);
        }

        [RelayCommand]
        private void ResetParserOptions()
        {
            var result = MessageBox.Show("Reset all parser options to default values?",
                                       "Confirm Reset",
                                       MessageBoxButton.YesNo,
                                       MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                var options = new FunctionParserOptions();
                SetParserOptions(options);
                _logger?.LogDebug("Reset parser options to defaults");
            }
        }

        [RelayCommand]
        private void ApplyFamilyToSubtree(EmbFolder? folder)
        {
            try
            {
                var root = folder ?? SelectedFolder;
                if (root == null)
                    return;

                var target = root.Family;

                void ApplyRecursively(EmbFolder f)
                {
                    f.Family = target;
                    if (f.Folders == null)
                        return;

                    foreach (var child in f.Folders)
                        ApplyRecursively(child);
                }

                ApplyRecursively(root);

                _logger?.LogDebug("Applied family {Family} to subtree of folder {Folder}", target, root.CoolName);
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error applying family to subtree");
            }
        }

        #endregion

        #region Validation

        public bool ValidateFolderFamilies(out string? errorMessage)
        {
            var missingTypes = new List<string>();

            if (!Folders.Any(f => f.Family == EmbFamily.Application))
                missingTypes.Add("Application");

            if (!Folders.Any(f => f.Family == EmbFamily.Middlewares))
                missingTypes.Add("Middlewares");

            if (missingTypes.Count > 0)
            {
                errorMessage = $"The following folder families must be assigned: {string.Join(", ", missingTypes)}";
                return false;
            }

            errorMessage = null;
            return true;
        }

        #endregion

        protected override void DisposeManagedResources()
        {
            _logger?.LogDebug("AnalysisConfigurationViewModel disposed");

            try
            {
                FolderTree.PropertyChanged -= FolderTree_PropertyChanged;
            }
            catch { }
        }
    }
}
