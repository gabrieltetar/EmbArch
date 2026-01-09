using Embarch.Features.Graph.ViewModels;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;

namespace Embarch.Features.Graph.Views
{
    public partial class GraphView : UserControl
    {
        private GraphViewModel? _vm;

        public GraphView()
        {
            InitializeComponent();
            DataContextChanged += OnDataContextChanged;
        }

        private void OnDataContextChanged(object? sender, DependencyPropertyChangedEventArgs e)
        {
            if (_vm != null)
                _vm.PropertyChanged -= Vm_PropertyChanged;

            _vm = DataContext as GraphViewModel;

            if (_vm != null)
                _vm.PropertyChanged += Vm_PropertyChanged;
        }

        private void Vm_PropertyChanged(object? s, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(GraphViewModel.SelectedGraph))
            {
                // view-only reaction (focus, animations, etc.)
            }
        }
    }
}