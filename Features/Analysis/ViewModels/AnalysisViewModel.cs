using CommunityToolkit.Mvvm.Input;
using Embarch.Common.ViewModels;
using Embarch.Core.Analysis;
using Embarch.Features.Graph.Services;
using Embarch.Infrastructure;
using Microsoft.Extensions.Logging;
using System;
using System.IO;
using System.Threading.Tasks;
using Embarch.Services;
using Embarch.Core.Models;
using Embarch.Common.Helpers; // for UIThreadHelper

namespace Embarch.Features.Analysis.ViewModels
{
    public sealed partial class AnalysisViewModel : ViewModelBase
    {
        private readonly IAnalysisFactory _analysisFactory;
        private readonly IAnalysisPersistenceService _analysisPersistence;
        private readonly AppState _appState;
        private readonly IDialogService _dialogService;
        private readonly ILogger<AnalysisViewModel> _logger;

        public AnalysisViewModel(
            IAnalysisFactory analysisFactory,
            IAnalysisPersistenceService analysisPersistence,
            AppState appState,
            IDialogService dialogService,
            ILogger<AnalysisViewModel> logger)
        {
            _analysisFactory = analysisFactory ?? throw new ArgumentNullException(nameof(analysisFactory));
            _analysisPersistence = analysisPersistence ?? throw new ArgumentNullException(nameof(analysisPersistence));
            _appState = appState ?? throw new ArgumentNullException(nameof(appState));
            _dialogService = dialogService ?? throw new ArgumentNullException(nameof(dialogService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Create an analysis for the given workspace content. Prompts the user whether to save it.
        /// If the user cancels the prompt, returns null. If user chooses Don't Save or Save, returns the created analysis.
        /// If saved, the analysis file is persisted and the workspace's AnalysisFilePaths is updated.
        /// </summary>
        public async Task<EmbAnalysis?> CreateAnalysisWithSavePromptAsync(EmbContent content, AnalysisLevel level = AnalysisLevel.Alpha)
        {
            if (content == null) throw new ArgumentNullException(nameof(content));

            // Create analysis using the dedicated analysis factory
            var analysis = _analysisFactory.CreateAnalysis(content, level);

            // Ensure analysis metadata name
            if (string.IsNullOrWhiteSpace(analysis.Metadata?.Name))
                analysis.Metadata.Name = $"Analysis_{analysis.Level}_{DateTime.Now:yyyyMMdd_HHmmss}";

            // Delegate save/persist logic to the overload that accepts an existing analysis
            return await CreateAnalysisWithSavePromptAsync(analysis).ConfigureAwait(false);
        }

        /// <summary>
        /// Prompt the user to save the provided analysis, persist if requested and add it to the current workspace in-memory.
        /// </summary>
        public async Task<EmbAnalysis?> CreateAnalysisWithSavePromptAsync(EmbAnalysis analysis)
        {
            if (analysis == null) throw new ArgumentNullException(nameof(analysis));

            // Ensure analysis metadata name
            if (string.IsNullOrWhiteSpace(analysis.Metadata?.Name))
                analysis.Metadata.Name = $"Analysis_{analysis.Level}_{DateTime.Now:yyyyMMdd_HHmmss}";

            // Ask user whether to save this analysis
            var prompt = await _dialogService.ShowSaveEntityPromptAsync("Analysis", analysis.Metadata.Name).ConfigureAwait(false);

            if (prompt == SaveChangesResult.Cancel)
            {
                _logger.LogInformation("User cancelled analysis creation");
                return null;
            }

            if (prompt == SaveChangesResult.Save)
            {
                try
                {
                    if (!string.IsNullOrEmpty(_appState.CurrentWorkspace?.WorkspacePath))
                    {
                        var analysisFullPath = _analysisPersistence.GenerateAnalysisFilePath(_appState.CurrentWorkspace.WorkspacePath, analysis.Metadata.Name);
                        var fileName = Path.GetFileName(analysisFullPath);

                        _analysisPersistence.SaveAnalysis(analysis, _appState.CurrentWorkspace.WorkspacePath, fileName);

                        // Modify workspace collections on UI thread to avoid cross-thread exceptions
                        await UIThreadHelper.InvokeOnUIThreadAsync(() =>
                        {
                            if (!_appState.CurrentWorkspace.AnalysisFilePaths.Contains(fileName))
                            {
                                _appState.CurrentWorkspace.AnalysisFilePaths.Add(fileName);
                                _appState.CurrentWorkspace.MarkDirty();
                            }
                        }).ConfigureAwait(false);

                        // Optionally inform the user (dialog service may handle its own marshalling)
                        await _dialogService.ShowErrorAsync($"Analysis saved: {fileName}", "Analysis").ConfigureAwait(false);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to save analysis");
                    await _dialogService.ShowErrorAsync($"Failed to save analysis: {ex.Message}", "Error").ConfigureAwait(false);
                }
            }

            // Add analysis instance to workspace in-memory so UI can show it immediately
            try
            {
                await UIThreadHelper.InvokeOnUIThreadAsync(() =>
                {
                    var workspace = _appState.CurrentWorkspace;
                    if (workspace != null)
                    {
                        if (!workspace.Analyses.Contains(analysis))
                        {
                            workspace.Analyses.Add(analysis);
                            workspace.MarkDirty();
                        }
                    }
                }).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to add analysis to workspace in-memory");
            }

            return analysis;
        }

        [RelayCommand]
        private async Task CreateAnalysisAsync()
        {
            try
            {
                var workspace = _appState.CurrentWorkspace;
                if (workspace?.Content == null || string.IsNullOrEmpty(workspace.WorkspacePath))
                {
                    // No workspace open
                    await _dialogService.ShowErrorAsync("No workspace is open. Open or create a workspace first.", "Error").ConfigureAwait(false);
                    return;
                }

                // Show configuration dialog so user can set name/description and folder families
                var config = await _dialogService.ShowAnalysisConfigurationDialogAsync().ConfigureAwait(false);

                if (config == null)
                {
                    // user cancelled or no folders available
                    return;
                }

                // Create analysis using factory (parser options and folder families are applied by the configuration dialog)
                var analysis = _analysisFactory.CreateAnalysis(workspace.Content, AnalysisLevel.Alpha);

                // Apply metadata from configuration
                if (!string.IsNullOrWhiteSpace(config.GraphName))
                    analysis.Metadata.Name = config.GraphName;

                if (!string.IsNullOrWhiteSpace(config.GraphDescription))
                    analysis.Metadata.Description = config.GraphDescription;

                var result = await CreateAnalysisWithSavePromptAsync(analysis).ConfigureAwait(false);

                if (result == null)
                {
                    // user cancelled during save prompt
                    return;
                }

                _logger.LogInformation("Analysis created");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create analysis");
                await _dialogService.ShowErrorAsync($"Failed to create analysis: {ex.Message}", "Error").ConfigureAwait(false);
            }
        }
    }
}
