using Embarch.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using WpfCanvas = System.Windows.Controls.Canvas;

namespace Embarch.Features.Graph.Canvas
{
    /// <summary>
    /// Attached behavior: when enabled on a Canvas, clicking an area that does NOT belong
    /// to a selectable element clears selection via SelectionManager.
    /// </summary>
    public static class CanvasBackgroundClick
    {
        public static readonly DependencyProperty IsEnabledProperty =
            DependencyProperty.RegisterAttached(
                "IsEnabled",
                typeof(bool),
                typeof(CanvasBackgroundClick),
                new PropertyMetadata(false, OnIsEnabledChanged));

        public static void SetIsEnabled(UIElement element, bool value) => element.SetValue(IsEnabledProperty, value);
        public static bool GetIsEnabled(UIElement element) => (bool)element.GetValue(IsEnabledProperty);

        private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is WpfCanvas canvas)
            {
                if ((bool)e.NewValue)
                    canvas.PreviewMouseLeftButtonDown += Canvas_PreviewMouseLeftButtonDown;
                else
                    canvas.PreviewMouseLeftButtonDown -= Canvas_PreviewMouseLeftButtonDown;
            }
        }

        private static void Canvas_PreviewMouseLeftButtonDown(object? sender, MouseButtonEventArgs e)
        {
            if (sender is not WpfCanvas canvas) return;

            // If the click hit a selectable element (or a descendant of one), do nothing.
            var source = e.OriginalSource as DependencyObject;
            if (source != null && HasSelectableAncestor(source))
                return;

            // Click was on background -> clear selection
            // Get SelectionManager from DI container
            var selectionManager = App.AppHost.Services.GetRequiredService<SelectionManager>();
            selectionManager.ClearSelection();

            // don't mark handled so other behaviors (panning, focus) can still process if needed
        }

        private static bool HasSelectableAncestor(DependencyObject? start)
        {
            if (start == null) return false;

            try
            {
                var current = start;
                while (current != null)
                {
                    if (current is FrameworkElement fe && fe.DataContext is ISelectable)
                        return true;
                    current = VisualTreeHelper.GetParent(current);
                }
            }
            catch (InvalidOperationException)
            {
                // Element may not be in visual tree - treat as not selectable
                return false;
            }
            return false;
        }
    }
}