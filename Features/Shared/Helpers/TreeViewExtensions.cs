using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Data;
using Embarch.Core.Models;
using Embarch.Features.Analysis.ViewModels;

namespace Embarch.Shared.Helpers
{
    /// <summary>
    /// Attached helpers for TreeViewItem depth calculation.
    /// Sets an attached property "Depth" on each TreeViewItem when it is loaded.
    /// </summary>
    public static class TreeViewExtensions
    {
        public static readonly DependencyProperty DepthProperty = DependencyProperty.RegisterAttached(
            "Depth",
            typeof(int),
            typeof(TreeViewExtensions),
            new PropertyMetadata(0));

        public static int GetDepth(DependencyObject obj) => (int)obj.GetValue(DepthProperty);
        public static void SetDepth(DependencyObject obj, int value) => obj.SetValue(DepthProperty, value);

        static TreeViewExtensions()
        {
            // Register a class handler so every TreeViewItem Loaded event is handled
            EventManager.RegisterClassHandler(typeof(TreeViewItem), FrameworkElement.LoadedEvent, new RoutedEventHandler(OnTreeViewItemLoaded));
        }

        private static void OnTreeViewItemLoaded(object sender, RoutedEventArgs e)
        {
            if (sender is not TreeViewItem tvi)
                return;

            int depth = 0;
            DependencyObject parent = VisualTreeHelper.GetParent(tvi);
            while (parent != null && parent is not TreeView)
            {
                if (parent is TreeViewItem)
                    depth++;

                parent = VisualTreeHelper.GetParent(parent);
            }

            SetDepth(tvi, depth);
            // Bind the container IsExpanded to the underlying data item's IsExpanded (or Folder.IsExpanded for wrappers)
            ApplyIsExpandedBinding(tvi);
            // Reapply binding if DataContext changes (virtualization / recycling)
            tvi.DataContextChanged += (s, ev) => ApplyIsExpandedBinding(tvi);
        }

        private static void ApplyIsExpandedBinding(TreeViewItem tvi)
        {
            try
            {
                // Clear any existing binding first
                BindingOperations.ClearBinding(tvi, TreeViewItem.IsExpandedProperty);

                var dc = tvi.DataContext;
                if (dc == null) return;

                if (dc is EmbFolder)
                {
                    var b = new Binding("IsExpanded") { Mode = BindingMode.TwoWay };
                    tvi.SetBinding(TreeViewItem.IsExpandedProperty, b);
                }
                // No wrapper types anymore; bind directly to EmbFolder.IsExpanded when available.
            }
            catch
            {
                // Swallow binding exceptions to avoid breaking UI load
            }
        }

        // Utility to find an ancestor of a given type in the visual tree
        public static T? FindAncestor<T>(DependencyObject? start) where T : DependencyObject
        {
            if (start == null) return null;
            var current = start;
            while (current != null)
            {
                if (current is T t)
                    return t;
                current = VisualTreeHelper.GetParent(current);
            }
            return null;
        }
    }
}
