using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;
using Embarch.Common.ViewModels;
using Embarch.Features.Graph.Canvas;
using Embarch.Features.Graph.Canvas.Elements;
using Embarch.Features.Graph.Models;
using Embarch.Features.Graph.UmlGraph;
using Embarch.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.ObjectModel;
using System.ComponentModel;

namespace Embarch.Features.Entity.ViewModels
{
    public partial class EntityViewModel : ViewModelBase, IRecipient<SelectionChangedMessage>
    {
        [ObservableProperty]
        private GraphModel? _selectedGraph;

        public ObservableCollection<EntityItemViewModel> Entities { get; } = new();

        private readonly AppState _appState;
        private readonly IMessenger _messenger;

        public EntityViewModel(AppState appState, IMessenger messenger)
        {
            _appState = appState ?? throw new ArgumentNullException(nameof(appState));
            _messenger = messenger ?? throw new ArgumentNullException(nameof(messenger));

            _appState.PropertyChanged += OnAppStatePropertyChanged;
            _messenger.Register<SelectionChangedMessage>(this);

            LoadEntitiesFromCurrentWorkspace();
        }

        public void Receive(SelectionChangedMessage message)
        {
            // When a function is selected in the graph view, select it in the entity view
            if (message.SelectedItem is FunctionElement selectedFunction)
            {
                // Find the corresponding method in the entity view
                foreach (var entity in Entities)
                {
                    foreach (var method in entity.Methods)
                    {
                        method.IsSelected = method.FunctionElement == selectedFunction;
                    }
                }
            }
            else
            {
                // Clear all selections if nothing or non-function is selected
                foreach (var entity in Entities)
                {
                    foreach (var method in entity.Methods)
                    {
                        method.IsSelected = false;
                    }
                }
            }
        }

        private void OnAppStatePropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(AppState.CurrentWorkspace))
            {
                LoadEntitiesFromCurrentWorkspace();
            }
        }

        partial void OnSelectedGraphChanged(GraphModel? oldValue, GraphModel? newValue)
        {
            LoadEntities();
        }

        private void LoadEntitiesFromCurrentWorkspace()
        {
            LoadEntities();
        }

        private void LoadEntities()
        {
            Entities.Clear();

            if (SelectedGraph == null)
                return;

            // Check if the selected graph is a UmlGraphModel
            if (SelectedGraph is UmlGraphModel umlGraph)
            {
                // Get entities from the UML elements in the graph
                foreach (var umlElement in umlGraph.Entities.OrderBy(e => e.Title))
                {
                    // Create entity view model from the UML element's functions
                    var entityVM = new EntityItemViewModel(umlElement.Title, umlElement.Functions, _messenger);
                    Entities.Add(entityVM);
                }
            }
        }

        protected override void DisposeManagedResources()
        {
            _appState.PropertyChanged -= OnAppStatePropertyChanged;
            _messenger.Unregister<SelectionChangedMessage>(this);
        }
    }

    public class EntityItemViewModel : ViewModelBase
    {
        public string Name { get; }
        public ObservableCollection<MethodItemViewModel> Methods { get; } = new();

        public EntityItemViewModel(string name, IEnumerable<FunctionElement> functions, IMessenger messenger)
        {
            Name = name ?? "Unknown";

            foreach (var function in functions.OrderBy(f => f.DisplayName))
            {
                Methods.Add(new MethodItemViewModel(function, messenger));
            }
        }
    }

    public partial class MethodItemViewModel : ObservableObject
    {
        public string Name { get; }
        public FunctionElement FunctionElement { get; }

        [ObservableProperty]
        private bool _isSelected;

        private readonly IMessenger _messenger;

        public MethodItemViewModel(FunctionElement functionElement, IMessenger messenger)
        {
            FunctionElement = functionElement ?? throw new ArgumentNullException(nameof(functionElement));
            _messenger = messenger ?? throw new ArgumentNullException(nameof(messenger));
            Name = functionElement.DisplayName ?? "Unknown";
        }

        public void SelectInGraphView()
        {
            // When clicked in entity view, select the function in the graph view
            var selectionManager = App.AppHost.Services.GetRequiredService<SelectionManager>();
            selectionManager.Select(FunctionElement, additive: false);
        }
    }
}
