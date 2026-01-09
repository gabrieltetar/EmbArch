using System.Collections;
using System.Windows;
using System.Windows.Controls;
using Embarch.Core.Models;
using Embarch.Shared.Converters;
using Embarch.Shared.Helpers;

namespace Embarch.Shared.Views
{
    public partial class FolderTreeView : UserControl
    {
        public FolderTreeView()
        {
            InitializeComponent();

            // Ensure converters are available as resources for static references in XAML
            if (!Resources.Contains("DepthToIndentConverter"))
                Resources.Add("DepthToIndentConverter", new TreeViewItemDepthToIndentConverter { IndentPerLevel = 14.0 });

            if (!Resources.Contains("FamilyBadgeConverter"))
                Resources.Add("FamilyBadgeConverter", new FolderFamilyToBadgeConverter());

            if (!Resources.Contains("FamilyBadgeColorConverter"))
                Resources.Add("FamilyBadgeColorConverter", new FolderFamilyToBadgeColorConverter());

            PART_Tree.SelectedItemChanged += PART_Tree_SelectedItemChanged;
        }

        public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(
            nameof(ItemsSource), typeof(IEnumerable), typeof(FolderTreeView), new PropertyMetadata(null));

        public static readonly DependencyProperty SelectedItemProperty = DependencyProperty.Register(
            nameof(SelectedItem), typeof(object), typeof(FolderTreeView), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

        public static readonly DependencyProperty SelectedFolderProperty = DependencyProperty.Register(
            nameof(SelectedFolder), typeof(EmbFolder), typeof(FolderTreeView), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

        public IEnumerable ItemsSource
        {
            get => (IEnumerable)GetValue(ItemsSourceProperty);
            set => SetValue(ItemsSourceProperty, value);
        }

        public object SelectedItem
        {
            get => GetValue(SelectedItemProperty);
            set => SetValue(SelectedItemProperty, value);
        }

        public EmbFolder SelectedFolder
        {
            get => (EmbFolder)GetValue(SelectedFolderProperty);
            set => SetValue(SelectedFolderProperty, value);
        }

        private void PART_Tree_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            SelectedItem = e.NewValue;

            if (e.NewValue is EmbFolder ef)
            {
                SelectedFolder = ef;
            }
            else
            {
                SelectedFolder = null;
            }
        }

        private void PART_Tree_PreviewMouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            // Toggle expand/collapse on double-click for the clicked TreeViewItem
            if (e.OriginalSource is DependencyObject dobj)
            {
                var tvi = Embarch.Shared.Helpers.TreeViewExtensions.FindAncestor<TreeViewItem>(dobj);
                if (tvi != null && tvi.DataContext is EmbFolder ef)
                {
                    ef.IsExpanded = !ef.IsExpanded;
                    e.Handled = true;
                }
            }
        }

        private void PART_Tree_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.Enter)
            {
                // Expand/collapse selected folder
                if (PART_Tree.SelectedItem is EmbFolder ef)
                {
                    ef.IsExpanded = !ef.IsExpanded;
                    e.Handled = true;
                }
            }
            else if (e.Key == System.Windows.Input.Key.Delete)
            {
                // Clear selection
                PART_Tree.SelectedItemChanged -= PART_Tree_SelectedItemChanged;
                SelectedItem = null;
                SelectedFolder = null;
                PART_Tree.SelectedItemChanged += PART_Tree_SelectedItemChanged;
                e.Handled = true;
            }
        }

        // Handlers wire-up by ItemContainerStyle in XAML to synchronize model's IsExpanded with TreeViewItem
        private void TreeViewItem_Loaded(object sender, RoutedEventArgs e)
        {
            if (sender is TreeViewItem tvi && tvi.DataContext is EmbFolder ef)
            {
                // Reflect model state in container
                tvi.IsExpanded = ef.IsExpanded;
            }
        }

        private void TreeViewItem_Expanded(object sender, RoutedEventArgs e)
        {
            if (sender is TreeViewItem tvi && tvi.DataContext is EmbFolder ef)
            {
                ef.IsExpanded = true;
            }
        }

        private void TreeViewItem_Collapsed(object sender, RoutedEventArgs e)
        {
            if (sender is TreeViewItem tvi && tvi.DataContext is EmbFolder ef)
            {
                ef.IsExpanded = false;
            }
        }
    }
}