using Embarch.Features.Entity.ViewModels;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Linq;
using System.Collections.Generic;

namespace Embarch.Features.Entity.Views
{
    public partial class EntityView : UserControl
    {
        public EntityView()
        {
            InitializeComponent();
        }

        private void MethodItem_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement { DataContext: MethodItemViewModel method })
            {
                method.SelectInGraphView();
                e.Handled = true;
            }
        }

        /// <summary>
        /// Returns the list of selected method view models currently shown in the EntityView.
        /// This allows dialogs to reuse the control and collect which functions the user selected.
        /// </summary>
        public IList<MethodItemViewModel> GetSelectedMethods()
        {
            if (DataContext is EntityViewModel vm)
            {
                return vm.Entities.SelectMany(e => e.Methods).Where(m => m.IsSelected).ToList();
            }

            return new List<MethodItemViewModel>();
        }
    }
}
