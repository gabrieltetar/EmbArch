using Embarch.Common.Helpers;
using Embarch.Features.Graph.Services;
using Embarch.Features.Workspace.Models;
using Embarch.Infrastructure;
using Microsoft.Extensions.Logging;
using System.IO;

namespace Embarch.Features.Workspace.Services
{
    public sealed class WorkspaceService : IWorkspaceService
    {
        private readonly AppState _appState;
        private readonly ILogger<WorkspaceService> _logger;
        private readonly IGraphPersistenceService _graphPersistence;
        private readonly IAnalysisPersistenceService _analysisPersistence;

        public WorkspaceService(AppState appState, ILogger<WorkspaceService> logger, IGraphPersistenceService graphPersistence, IAnalysisPersistenceService analysisPersistence)
        {
            _appState = appState ?? throw new ArgumentNullException(nameof(appState));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _graphPersistence = graphPersistence ?? throw new ArgumentNullException(nameof(graphPersistence));
            _analysisPersistence = analysisPersistence ?? throw new ArgumentNullException(nameof(analysisPersistence));
        }

        public WorkspaceModel? Current => _appState.CurrentWorkspace;

        public async Task<bool> TryLoadAsync(string path, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                _logger.LogDebug("TryLoadAsync: invalid or missing path: {Path}", path);
                return false;
            }

            try
            {
                // Offload CPU/file bound work so we don't block the UI thread.
                return await Task.Run(() =>
                {
                    if (cancellationToken.IsCancellationRequested) return false;

                    try
                    {
                        if (WorkspaceModel.TryLoad(path, out var ws) && ws != null)
                        {
                            // Load graphs from saved graph files
                            LoadGraphFiles(ws);

                            // ensure AppState update happens on UI thread when available
                            UIThreadHelper.InvokeOnUIThreadIfAvailable(() => _appState.CurrentWorkspace = ws);
                            Properties.Settings.Default.LastWorkspacePath = path;
                            Properties.Settings.Default.Save();
                            _logger.LogInformation("Workspace loaded: {Path}", path);
                            return true;
                        }

                        _logger.LogWarning("Workspace.TryLoad returned false for path: {Path}", path);
                        return false;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Failed to load workspace from {Path}", path);
                        return false;
                    }
                }, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                _logger.LogDebug("TryLoadAsync cancelled for {Path}", path);
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error in TryLoadAsync for {Path}", path);
                return false;
            }
        }

        private void LoadGraphFiles(WorkspaceModel workspace)
        {
            if (workspace.WorkspacePath == null || workspace.Content == null)
                return;

            try
            {
                var graphsFolder = _graphPersistence.GetGraphsFolder(workspace.WorkspacePath);

                foreach (var relativePath in workspace.GraphFilePaths)
                {
                    try
                    {
                        var graphFilePath = Path.Combine(graphsFolder, relativePath);
                        var graph = _graphPersistence.LoadGraph(graphFilePath, workspace.Content);

                        if (graph != null)
                        {
                            workspace.Graphs.Add(graph);
                            _logger.LogDebug("Loaded graph: {GraphName}", graph.Metadata.Name);
                        }
                        else
                        {
                            _logger.LogWarning("Failed to load graph from: {Path}", graphFilePath);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error loading graph file: {Path}", relativePath);
                    }
                }

                // Load analyses saved alongside graphs
                LoadAnalysisFiles(workspace);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading graph files for workspace");
            }
        }

        private void LoadAnalysisFiles(WorkspaceModel workspace)
        {
            if (workspace.WorkspacePath == null)
                return;

            try
            {
                var graphsFolder = _graphPersistence.GetGraphsFolder(workspace.WorkspacePath);

                foreach (var relativePath in workspace.AnalysisFilePaths)
                {
                    try
                    {
                        var analysisFilePath = Path.Combine(graphsFolder, relativePath);
                        var analysis = _analysisPersistence.LoadAnalysis(analysisFilePath);

                        if (analysis != null)
                        {
                            workspace.Analyses.Add(analysis);
                            _logger.LogDebug("Loaded analysis: {Level}", analysis.Level);
                        }
                        else
                        {
                            _logger.LogWarning("Failed to load analysis from: {Path}", analysisFilePath);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error loading analysis file: {Path}", relativePath);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading analysis files for workspace");
            }
        }

        public Task<bool> TryLoadLastAsync(CancellationToken cancellationToken = default)
        {
            var settingsPath = Properties.Settings.Default.LastWorkspacePath;
            return TryLoadAsync(settingsPath, cancellationToken);
        }

        public void SaveLastPath(string path)
        {
            try
            {
                Properties.Settings.Default.LastWorkspacePath = path;
                Properties.Settings.Default.Save();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to save last workspace path: {Path}", path);
            }
        }

        public async Task<bool> CreateNewAsync(string path, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                _logger.LogDebug("CreateNewAsync: invalid path");
                return false;
            }

            try
            {
                return await Task.Run(() =>
                {
                    if (cancellationToken.IsCancellationRequested) return false;

                    try
                    {
                        // Extract directory from path if it's a file path
                        string? directory = Path.GetDirectoryName(path);
                        if (string.IsNullOrEmpty(directory))
                        {
                            _logger.LogWarning("Could not determine directory from path: {Path}", path);
                            return false;
                        }

                        // Create workspace with lazy loading (don't load all files immediately)
                        var ws = new WorkspaceModel(directory)
                        {
                            WorkspacePath = path
                        };

                        ws.Save();

                        // Persist last path using existing method
                        SaveLastPath(path);

                        // Update AppState on UI thread when possible to keep bindings safe
                        UIThreadHelper.InvokeOnUIThreadIfAvailable(() => _appState.CurrentWorkspace = ws);

                        _logger.LogInformation("Created new workspace at {Path}", path);
                        return true;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Failed to create workspace at {Path}", path);
                        return false;
                    }
                }, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                _logger.LogDebug("CreateNewAsync cancelled for {Path}", path);
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error in CreateNewAsync for {Path}", path);
                return false;
            }
        }
    }
}