using Embarch.Features.Entity.Views;
using Embarch.Features.Entity.ViewModels;
using Embarch.Features.Graph.GraphConfiguration;
using Embarch.Features.Graph.GraphConfiguration.ViewModels;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace Embarch.Features.Graph.GraphConfiguration
{
    public partial class GraphConfigurationView : Window
    {
        public GraphConfigurationView()
        {
            InitializeComponent();
        }

        private void Ok_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is GraphConfigurationViewModel vm)
            {
                // Collect selected methods from embedded EntityView
                var selected = EntitySelector.GetSelectedMethods();
                vm.SetSelectedMethods(selected.Select(m => m.FunctionElement.GetBackendFunction()).Where(f => f != null).ToList());

                this.DialogResult = true;
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
        }
    }
}