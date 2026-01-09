using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Embarch.Core.Analysis;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace Embarch.Features.Graph.GraphConfiguration.ViewModels
{
    public partial class GraphConfigurationViewModel : ObservableObject
    {
        [ObservableProperty]
        private string _graphName = string.Empty;

        [ObservableProperty]
        private string _graphDescription = string.Empty;

        private List<EmbFunction> _selectedFunctions = new();

        public IReadOnlyList<EmbFunction> SelectedFunctions => _selectedFunctions;

        public void SetSelectedMethods(List<EmbFunction?> functions)
        {
            _selectedFunctions = functions.Where(f => f != null).ToList()!;
        }
    }
}