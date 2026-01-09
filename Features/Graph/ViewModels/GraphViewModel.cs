using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Embarch.Common.ViewModels;
using Embarch.Features.Graph.Canvas;
using Embarch.Features.Graph.Canvas.Elements;
using Embarch.Features.Graph.Models;
using Embarch.Features.Graph.Services;
using Embarch.Features.Workspace.ViewModels;
using Embarch.Infrastructure;
using Embarch.Services;
using Microsoft.Extensions.Logging;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using static Embarch.Core.Constants.DialogConstants;
using Embarch.Core.Analysis;
using Embarch.Features.Analysis.ViewModels;

namespace Embarch.Features.Graph.ViewModels
{
    /// <summary>
    /// ViewModel for GraphView. Exposes a collection of GraphModel and the selected graph.
    /// Implements IRecipient to receive workspace change messages.
    /// </summary>
    public partial class GraphViewModel : ViewModelBase, IRecipient<WorkspaceChangedMessage>
    {
        private readonly IGraphFactory _graphService;
        private readonly IDialogService _dialogService;
        private readonly AppState _appState;
        private readonly ILogger<GraphViewModel> _logger;
        private readonly IMessenger _messenger;
        private readonly IGraphPersistenceService _graphPersistence;
        private readonly AnalysisViewModel _analysisViewModel;
        private readonly SelectionManager _selectionManager;

        public ObservableCollection<CanvasElementModel> Elements { get; } = new();

        // Expose graphs from the workspace
        public ObservableCollection<GraphModel> Graphs { get; } = new();

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(CurrentElements))]
        [NotifyCanExecuteChangedFor(nameof(RemoveSelectedGraphCommand))]
        [NotifyCanExecuteChangedFor(nameof(SaveSelectedGraphCommand))]
        private GraphModel? _selectedGraph;

        [ObservableProperty]
        private bool _showConnectionBeams = true;

        [ObservableProperty]
        private bool _showConnectionArrows = true;

        // Expose the current elements for binding
        public ObservableCollection<CanvasElementModel> CurrentElements =>
            SelectedGraph?.CanvasElements ?? _emptyElements;

        private readonly ObservableCollection<CanvasElementModel> _emptyElements = new();

        partial void OnSelectedGraphChanged(GraphModel? oldValue, GraphModel? newValue)
        {
            _selectionManager.ClearSelection();

            UnsubscribeFromElements(oldValue);
            Elements.Clear();
            if (newValue?.CanvasElements != null)
            {
                foreach (var element in newValue.CanvasElements)
                {
                    Elements.Add(element);
                }
            }
            SubscribeToElements(newValue);
        }

        private void SubscribeToElements(GraphModel? graph)
        {
            if (graph?.CanvasElements != null)
            {
                graph.CanvasElements.CollectionChanged += Elements_CollectionChanged;

                // Subscribe to property changes on each element
                foreach (var element in graph.CanvasElements)
                {
                    element.PropertyChanged += Element_PropertyChanged;
                }
            }
        }

        private void UnsubscribeFromElements(GraphModel? graph)
        {
            if (graph?.CanvasElements != null)
            {
                graph.CanvasElements.CollectionChanged -= Elements_CollectionChanged;

                // Unsubscribe from property changes on each element
                foreach (var element in graph.CanvasElements)
                {
                    element.PropertyChanged -= Element_PropertyChanged;
                }
            }
        }

        private void Elements_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            // Subscribe/unsubscribe to new/removed elements
            if (e.NewItems != null)
            {
                foreach (CanvasElementModel element in e.NewItems)
                {
                    element.PropertyChanged += Element_PropertyChanged;
                }
            }

            if (e.OldItems != null)
            {
                foreach (CanvasElementModel element in e.OldItems)
                {
                    element.PropertyChanged -= Element_PropertyChanged;
                }
            }

            // Recalculate canvas size when elements are added/removed
            OnPropertyChanged(nameof(CurrentElements));
        }

        private void Element_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            // Element property changes no longer affect canvas sizing
        }

        [RelayCommand]
        private async Task AddGraphAsync()
        {
            if (_appState.CurrentWorkspace?.Content == null)
                return;

            try
            {
                var result = await _dialogService.ShowAnalysisConfigurationDialogAsync().ConfigureAwait(true);
                if (result == null || !result.Success)
                    return;

                // Create analysis via AnalysisViewModel which handles prompt & optional save
                var analysis = await _analysisViewModel.CreateAnalysisWithSavePromptAsync(_appState.CurrentWorkspace.Content, AnalysisLevel.Alpha).ConfigureAwait(false);

                if (analysis == null)
                {
                    // user cancelled during analysis prompt
                    _logger.LogInformation("Graph creation cancelled by user during analysis step");
                    return;
                }

                // Create graph from analysis
                var graph = _graphService.CreateUmlGraphModelFromAnalysis(analysis);

                // Update graph metadata with values from dialog
                graph.Metadata.Name = result.GraphName;
                graph.Metadata.Description = result.GraphDescription;

                _appState.CurrentWorkspace.AddGraph(graph);
                Graphs.Add(graph);
                SelectedGraph = graph;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to add graph");
                await _dialogService.ShowErrorAsync($"Failed to create graph: {ex.Message}", ErrorTitle);
            }
        }

        [RelayCommand(CanExecute = nameof(CanRemoveSelectedGraph))]
        private async Task RemoveSelectedGraphAsync()
        {
            if (SelectedGraph == null || _appState.CurrentWorkspace == null)
                return;

            try
            {
                var graphToRemove = SelectedGraph;
                var currentIndex = Graphs.IndexOf(graphToRemove);

                _logger.LogInformation("Removing graph: {GraphName}", graphToRemove.Metadata.Name);

                // Select another graph before removing
                if (Graphs.Count > 1)
                {
                    SelectedGraph = currentIndex > 0
                        ? Graphs[currentIndex - 1]
                        : Graphs[currentIndex + 1];
                }
                else
                {
                    SelectedGraph = null;
                }

                _appState.CurrentWorkspace.RemoveGraph(graphToRemove);
                Graphs.Remove(graphToRemove);

                _logger.LogInformation("Graph removed successfully: {GraphName}", graphToRemove.Metadata.Name);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to remove graph: {GraphName}",
                    SelectedGraph?.Metadata.Name ?? UnknownValue);
                await _dialogService.ShowErrorAsync(
                    $"Failed to remove graph: {ex.Message}",
                    ErrorTitle).ConfigureAwait(false);
            }
        }

        private bool CanRemoveSelectedGraph() => SelectedGraph != null;

        [RelayCommand(CanExecute = nameof(CanSaveSelectedGraph))]
        private async Task SaveSelectedGraphAsync()
        {
            if (SelectedGraph == null || _appState.CurrentWorkspace?.WorkspacePath == null)
                return;

            try
            {
                // Prompt user with generic save dialog for this graph
                var prompt = await _dialogService.ShowSaveEntityPromptAsync("Graph", SelectedGraph.Metadata.Name).ConfigureAwait(false);

                if (prompt != SaveChangesResult.Save)
                {
                    // User chose Don't Save or Cancel — abort save
                    _logger.LogInformation("User chose not to save graph: {GraphName} (choice: {Choice})", SelectedGraph.Metadata.Name, prompt);
                    return;
                }

                _logger.LogInformation("Saving graph: {GraphName}", SelectedGraph.Metadata.Name);

                _graphPersistence.SaveGraph(SelectedGraph, _appState.CurrentWorkspace.WorkspacePath);

                // Track the graph file path in the workspace
                var graphFilePath = _graphPersistence.GenerateGraphFilePath(
                    _appState.CurrentWorkspace.WorkspacePath,
                    SelectedGraph.Metadata.Name);

                var relativePath = Path.GetFileName(graphFilePath);
                if (!_appState.CurrentWorkspace.GraphFilePaths.Contains(relativePath))
                {
                    _appState.CurrentWorkspace.GraphFilePaths.Add(relativePath);
                    _appState.CurrentWorkspace.MarkDirty();
                }

                _logger.LogInformation("Graph saved successfully: {GraphFilePath}", graphFilePath);
                await _dialogService.ShowErrorAsync(
                    $"Graph '{SelectedGraph.Metadata.Name}' saved successfully!",
                    "Success").ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to save graph: {GraphName}",
                    SelectedGraph?.Metadata.Name ?? "Unknown");
                await _dialogService.ShowErrorAsync(
                    $"Failed to save graph: {ex.Message}",
                    "Error").ConfigureAwait(false);
            }
        }

        private bool CanSaveSelectedGraph() => SelectedGraph != null;

        public GraphViewModel(
            IDialogService dialogService,
            IGraphFactory graphService,
            AppState appState,
            ILogger<GraphViewModel> logger,
            IMessenger messenger,
            IGraphPersistenceService graphPersistence,
            AnalysisViewModel analysisViewModel,
            SelectionManager selectionManager)
        {
            _graphService = graphService ?? throw new ArgumentNullException(nameof(graphService));
            _appState = appState ?? throw new ArgumentNullException(nameof(appState));
            _dialogService = dialogService ?? throw new ArgumentNullException(nameof(dialogService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _messenger = messenger ?? throw new ArgumentNullException(nameof(messenger));
            _graphPersistence = graphPersistence ?? throw new ArgumentNullException(nameof(graphPersistence));
            _analysisViewModel = analysisViewModel ?? throw new ArgumentNullException(nameof(analysisViewModel));
            _selectionManager = selectionManager ?? throw new ArgumentNullException(nameof(selectionManager));

            // Register to receive workspace change messages
            _messenger.Register<WorkspaceChangedMessage>(this);

            // Subscribe to workspace changes to sync graphs
            _appState.PropertyChanged += OnAppStatePropertyChanged;
            SyncGraphsFromWorkspace();
        }

        /// <summary>
        /// Receives workspace change messages from the messenger.
        /// </summary>
        public void Receive(WorkspaceChangedMessage message)
        {
            _logger.LogDebug("Received workspace change message: {ChangeType}", message.ChangeType);

            // React to workspace changes
            switch (message.ChangeType)
            {
                case WorkspaceChangeType.Loaded:
                case WorkspaceChangeType.Created:
                    _logger.LogInformation("Workspace {Type}: {Path}", message.ChangeType, message.WorkspacePath);
                    break;
                case WorkspaceChangeType.Closed:
                    _logger.LogInformation("Workspace closed");
                    break;
            }
        }

        private void OnAppStatePropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(AppState.CurrentWorkspace))
            {
                SyncGraphsFromWorkspace();
            }
        }

        private void SyncGraphsFromWorkspace()
        {
            Graphs.Clear();
            if (_appState.CurrentWorkspace?.Graphs != null)
            {
                foreach (var graph in _appState.CurrentWorkspace.Graphs)
                {
                    Graphs.Add(graph);
                }
            }
            // Reset selection if current graph no longer exists
            if (SelectedGraph != null && !Graphs.Contains(SelectedGraph))
            {
                SelectedGraph = Graphs.FirstOrDefault();
            }
        }

        protected override void DisposeManagedResources()
        {
            // Dispose managed resources
            _appState.PropertyChanged -= OnAppStatePropertyChanged;
            UnsubscribeFromElements(SelectedGraph);

            // Unregister from messenger
            _messenger.Unregister<WorkspaceChangedMessage>(this);
        }
    }
}