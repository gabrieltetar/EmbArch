using CommunityToolkit.Mvvm.Messaging;
using Embarch.Core.Analysis;
using Embarch.Features.Graph.Canvas;
using Embarch.Features.Graph.Canvas.Elements;
using Embarch.Features.Graph.Models;
using System.Collections.ObjectModel;

namespace Embarch.Features.Graph.UmlGraph
{
    public sealed class UmlGraphModel : GraphModel, IRecipient<SelectionChangedMessage>, IDisposable
    {
        private readonly IMessenger _messenger;
        private readonly Dictionary<EmbFunction, FunctionElement> _functionToElementMap = new();
        private readonly List<FunctionConnector> _functionCallArrows = new();
        private bool _disposed = false;

        public ObservableCollection<UmlClassElement> Entities { get; set; } = [];
        public ObservableCollection<ConnectorElement> Connectors { get; set; } = [];
        public ObservableCollection<ConnectionBeam> Beams { get; set; } = [];

        public EmbAnalysis Analysis { get; }

        public UmlGraphModel(EmbAnalysis analysis)
            : this(analysis, WeakReferenceMessenger.Default)
        {
        }

        public UmlGraphModel(EmbAnalysis analysis, IMessenger messenger)
            : base()
        {
            Analysis = analysis ?? throw new ArgumentNullException(nameof(analysis));
            _messenger = messenger ?? throw new ArgumentNullException(nameof(messenger));

            // Register to receive selection change messages
            _messenger.Register<SelectionChangedMessage>(this);

            // Use null-conditional operator and collection expression for more concise, safe code
            if (analysis?.Entities is { } entities)
            {
                // Create a mapping from EmbEntity to UmlClassElement for relationship lookup
                var entityToElementMap = new Dictionary<EmbEntity, UmlClassElement>();

                foreach (var e in entities)
                {
                    var element = new UmlClassElement(e);
                    Entities.Add(element);
                    CanvasElements.Add(element);
                    entityToElementMap[e] = element;

                    // Map each function to its FunctionElement for lookup
                    foreach (var functionElement in element.Functions)
                    {
                        var backendFunction = functionElement.GetBackendFunction();
                        if (backendFunction != null)
                        {
                            _functionToElementMap[backendFunction] = functionElement;
                        }
                    }
                }

                // Apply default placement to position elements on canvas
                CanvasElementPlacer.DefaultUmlPlacement(Entities.ToList());

                // Create connection beams based on entity relationships
                CreateConnectionBeams(entities, entityToElementMap);
            }
        }

        public void Receive(SelectionChangedMessage message)
        {
            // Clear previous function call arrows
            ClearFunctionCallArrows();

            // If a function is selected, create arrows to its called functions
            if (message.SelectedItem is FunctionElement selectedFunction)
            {
                CreateFunctionCallArrows(selectedFunction);
            }
        }

        private void CreateFunctionCallArrows(FunctionElement selectedFunction)
        {
            var backendFunction = selectedFunction.GetBackendFunction();
            if (backendFunction?.CalledFunctions == null || backendFunction.CalledFunctions.Count == 0)
                return;

            // Create arrows to each called function
            foreach (var calledFunctionName in backendFunction.CalledFunctions)
            {
                // Find the target function element(s) with matching name
                var targetFunctions = _functionToElementMap
                    .Where(kvp => kvp.Key.Name == calledFunctionName)
                    .Select(kvp => kvp.Value)
                    .ToList();

                foreach (var targetFunction in targetFunctions)
                {
                    var arrow = new FunctionConnector(selectedFunction, targetFunction)
                    {
                        StrokeThickness = 2.0,
                        Z = 200 // Above everything else (UML elements at Z=100)
                    };

                    _functionCallArrows.Add(arrow);
                    CanvasElements.Add(arrow);
                }
            }
        }

        private void ClearFunctionCallArrows()
        {
            foreach (var arrow in _functionCallArrows)
            {
                CanvasElements.Remove(arrow);
            }
            _functionCallArrows.Clear();
        }

        private void CreateConnectionBeams(List<EmbEntity> entities, Dictionary<EmbEntity, UmlClassElement> entityToElementMap)
        {
            foreach (var entity in entities)
            {
                var relatedEntities = entity.GetRelatedEntities();
                if (relatedEntities == null || relatedEntities.Count == 0)
                    continue;

                if (!entityToElementMap.TryGetValue(entity, out var sourceElement))
                    continue;

                foreach (var relatedEntity in relatedEntities)
                {
                    if (entityToElementMap.TryGetValue(relatedEntity, out var targetElement))
                    {
                        var beam = new ConnectionBeam(sourceElement, targetElement);
                        CanvasElementPlacer.SetBeamZOrder(beam); // Set Z-order to appear behind
                        Beams.Add(beam);
                        CanvasElements.Add(beam);
                    }
                }
            }
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            // Unregister from messenger
            _messenger.Unregister<SelectionChangedMessage>(this);

            // Clear function call arrows
            ClearFunctionCallArrows();

            _disposed = true;
        }
    }
}