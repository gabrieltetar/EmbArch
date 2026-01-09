using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using Embarch.Core.Models;
using Embarch.Features.Analysis.ViewModels;
using Embarch.Shared.Converters;
using Embarch.Shared.Helpers;

namespace Embarch.Features.Analysis.Views
{
    /// <summary>
    /// Interaction logic for AnalysisConfigurationView.xaml
    /// </summary>
    public partial class AnalysisConfigurationView : Window
    {
        public AnalysisConfigurationView()
        {
            InitializeComponent();
            // Inject converters used by inline TreeView templates
            if (!Resources.Contains("DepthToIndentConverter"))
                Resources.Add("DepthToIndentConverter", new Embarch.Shared.Converters.TreeViewItemDepthToIndentConverter { IndentPerLevel = 14.0 });

            if (!Resources.Contains("FamilyBadgeConverter"))
                Resources.Add("FamilyBadgeConverter", new Embarch.Shared.Converters.FolderFamilyToBadgeConverter());

            if (!Resources.Contains("FamilyBadgeColorConverter"))
                Resources.Add("FamilyBadgeColorConverter", new Embarch.Shared.Converters.FolderFamilyToBadgeColorConverter());

            Loaded += AnalysisConfigurationView_Loaded;
        }

        private void AnalysisConfigurationView_Loaded(object? sender, RoutedEventArgs e)
        {
            const double verticalMargin = 16.0; // top and bottom margin

            // If this window has an owner, size to 50% of owner width and owner's height minus margins.
            if (Owner != null)
            {
                Width = Owner.Width * 0.5;
                Height = Math.Max(100, Owner.Height - (2 * verticalMargin));

                // Position centered horizontally relative to owner, and offset from top by the margin
                Left = Owner.Left + (Owner.Width - Width) / 2;
                Top = Owner.Top + verticalMargin;
            }
            else
            {
                // Fallback to primary screen working area
                var wa = SystemParameters.WorkArea;
                Width = wa.Width * 0.5;
                Height = Math.Max(100, wa.Height - (2 * verticalMargin));

                Left = wa.Left + (wa.Width - Width) / 2;
                Top = wa.Top + verticalMargin;

                WindowStartupLocation = WindowStartupLocation.Manual;
            }
        }

        private void FolderTreeView_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            if (DataContext is AnalysisConfigurationViewModel vm)
            {
                if (e.NewValue is EmbFolder ef)
                {
                    vm.SelectedFolder = ef;
                }
                else
                {
                    vm.SelectedFolder = null;
                }

                vm.SelectedItem = e.NewValue;
            }
        }

        // Mirror FolderTreeView behavior: double-click toggles expansion
        private void PART_Tree_PreviewMouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (e.OriginalSource is DependencyObject dobj)
            {
                var tvi = TreeViewExtensions.FindAncestor<TreeViewItem>(dobj);
                if (tvi != null)
                {
                    if (tvi.DataContext is EmbFolder ef)
                    {
                        ef.IsExpanded = !ef.IsExpanded;
                        e.Handled = true;
                    }
                }
            }
        }

        // Mirror FolderTreeView behavior: Enter toggles expansion; Delete clears selection
        private void PART_Tree_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                if (FolderTree.SelectedItem is EmbFolder ef)
                {
                    ef.IsExpanded = !ef.IsExpanded;
                    e.Handled = true;
                }
            }
            else if (e.Key == Key.Delete)
            {
                if (DataContext is AnalysisConfigurationViewModel vm)
                {
                    // Clear selection in viewmodel
                    vm.SelectedItem = null;
                    vm.SelectedFolder = null;
                }

                // Clear keyboard focus so selection visually clears
                Keyboard.ClearFocus();

                e.Handled = true;
            }
        }
    }
}
