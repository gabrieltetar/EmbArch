using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using WpfCanvas = System.Windows.Controls.Canvas;

namespace Embarch.Features.Graph.Canvas
{
    /// <summary>
    /// Attached behavior that enables panning by transforming the entire canvas.
    /// When enabled, clicking and dragging on empty canvas areas will pan the view.
    /// </summary>
    public static class CanvasPan
    {
        public static readonly DependencyProperty IsEnabledProperty =
            DependencyProperty.RegisterAttached(
                "IsEnabled",
                typeof(bool),
                typeof(CanvasPan),
                new PropertyMetadata(false, OnIsEnabledChanged));

        public static void SetIsEnabled(UIElement element, bool value) => element.SetValue(IsEnabledProperty, value);
        public static bool GetIsEnabled(UIElement element) => (bool)element.GetValue(IsEnabledProperty);

        public static readonly DependencyProperty PanOffsetProperty =
            DependencyProperty.RegisterAttached(
                "PanOffset",
                typeof(Point),
                typeof(CanvasPan),
                new PropertyMetadata(new Point(0, 0), OnPanOffsetChanged));

        public static void SetPanOffset(UIElement element, Point value) => element.SetValue(PanOffsetProperty, value);
        public static Point GetPanOffset(UIElement element) => (Point)element.GetValue(PanOffsetProperty);

        private static readonly DependencyProperty PanStateProperty =
            DependencyProperty.RegisterAttached("PanState", typeof(PanState), typeof(CanvasPan), new PropertyMetadata(null));

        private class PanState
        {
            public bool IsPanning;
            public Point StartMousePosition;
            public Point StartPanOffset;
        }

        private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ItemsControl itemsControl)
            {
                if ((bool)e.NewValue)
                {
                    itemsControl.PreviewMouseLeftButtonDown += ItemsControl_PreviewMouseLeftButtonDown;
                    itemsControl.PreviewMouseMove += ItemsControl_PreviewMouseMove;
                    itemsControl.PreviewMouseLeftButtonUp += ItemsControl_PreviewMouseLeftButtonUp;
                    itemsControl.LostMouseCapture += ItemsControl_LostMouseCapture;
                    itemsControl.Loaded += ItemsControl_Loaded;
                }
                else
                {
                    itemsControl.PreviewMouseLeftButtonDown -= ItemsControl_PreviewMouseLeftButtonDown;
                    itemsControl.PreviewMouseMove -= ItemsControl_PreviewMouseMove;
                    itemsControl.PreviewMouseLeftButtonUp -= ItemsControl_PreviewMouseLeftButtonUp;
                    itemsControl.LostMouseCapture -= ItemsControl_LostMouseCapture;
                    itemsControl.Loaded -= ItemsControl_Loaded;
                }
            }
        }

        private static void ItemsControl_Loaded(object sender, RoutedEventArgs e)
        {
            if (sender is ItemsControl itemsControl)
            {
                var canvas = FindCanvas(itemsControl);
                if (canvas != null)
                {
                    EnsureCanvasTransform(canvas);
                }
            }
        }

        private static void OnPanOffsetChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ItemsControl itemsControl)
            {
                var canvas = FindCanvas(itemsControl);
                if (canvas != null)
                {
                    UpdateCanvasTransform(canvas);
                }
            }
        }

        private static void UpdateCanvasTransform(WpfCanvas canvas)
        {
            try
            {
                EnsureCanvasTransform(canvas);

                // Get pan offset from the ItemsControl that owns this canvas
                var itemsControl = FindItemsControl(canvas);
                if (itemsControl == null) return;

                var panOffset = GetPanOffset(itemsControl);
                var zoom = CanvasZoom.GetCurrentZoom(itemsControl);

                if (canvas.RenderTransform is TransformGroup transformGroup)
                {
                    var scale = transformGroup.Children.OfType<ScaleTransform>().FirstOrDefault();
                    var translate = transformGroup.Children.OfType<TranslateTransform>().FirstOrDefault();

                    if (scale != null)
                    {
                        scale.ScaleX = zoom;
                        scale.ScaleY = zoom;
                    }

                    if (translate != null)
                    {
                        translate.X = panOffset.X;
                        translate.Y = panOffset.Y;
                    }
                }
            }
            catch (InvalidOperationException)
            {
                // Element may not be in visual tree yet - ignore
            }
        }

        private static void EnsureCanvasTransform(WpfCanvas canvas)
        {
            if (canvas.RenderTransform is not TransformGroup)
            {
                var transformGroup = new TransformGroup();
                // Order: Scale first, then Translate
                // This ensures: Final = (Position * Scale) + Translate
                transformGroup.Children.Add(new ScaleTransform(1, 1));
                transformGroup.Children.Add(new TranslateTransform(0, 0));
                canvas.RenderTransform = transformGroup;
                canvas.RenderTransformOrigin = new Point(0, 0);
            }
        }

        private static void ItemsControl_PreviewMouseLeftButtonDown(object? sender, MouseButtonEventArgs e)
        {
            if (sender is not ItemsControl itemsControl) return;

            // Don't start panning if the event was already handled (e.g., by element drag)
            if (e.Handled)
                return;

            // Don't pan if a child element has captured the mouse
            if (Mouse.Captured != null && Mouse.Captured != itemsControl)
                return;

            // Don't pan if the click was on a selectable element
            if (IsClickOnSelectableElement(e.OriginalSource as DependencyObject))
                return;

            var canvas = FindCanvas(itemsControl);
            if (canvas == null) return;

            // Allow background panning from anywhere on the ItemsControl
            itemsControl.CaptureMouse();
            itemsControl.Cursor = Cursors.Hand;

            var currentPanOffset = GetPanOffset(itemsControl);
            var startPos = e.GetPosition(itemsControl);

            var state = new PanState
            {
                IsPanning = true,
                StartMousePosition = startPos,
                StartPanOffset = currentPanOffset
            };

            itemsControl.SetValue(PanStateProperty, state);
            e.Handled = true;
        }

        private static bool IsClickOnSelectableElement(DependencyObject? source)
        {
            if (source == null) return false;

            try
            {
                var current = source;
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

        private static void ItemsControl_PreviewMouseMove(object? sender, MouseEventArgs e)
        {
            if (sender is not ItemsControl itemsControl) return;
            var state = itemsControl.GetValue(PanStateProperty) as PanState;

            if (state == null || !state.IsPanning)
                return;

            // Only pan if the ItemsControl itself has mouse capture
            // (prevents panning while dragging elements)
            if (!itemsControl.IsMouseCaptured)
                return;

            var currentPosition = e.GetPosition(itemsControl);

            var deltaX = currentPosition.X - state.StartMousePosition.X;
            var deltaY = currentPosition.Y - state.StartMousePosition.Y;

            var newPanOffset = new Point(
                state.StartPanOffset.X + deltaX,
                state.StartPanOffset.Y + deltaY);

            SetPanOffset(itemsControl, newPanOffset);
            e.Handled = true;
        }

        private static void ItemsControl_PreviewMouseLeftButtonUp(object? sender, MouseButtonEventArgs e)
        {
            if (sender is not ItemsControl itemsControl) return;
            var state = itemsControl.GetValue(PanStateProperty) as PanState;

            if (state == null) return;

            state.IsPanning = false;
            itemsControl.ReleaseMouseCapture();
            itemsControl.Cursor = Cursors.Arrow;
            itemsControl.ClearValue(PanStateProperty);
            e.Handled = true;
        }

        private static void ItemsControl_LostMouseCapture(object? sender, MouseEventArgs e)
        {
            if (sender is not ItemsControl itemsControl) return;
            var state = itemsControl.GetValue(PanStateProperty) as PanState;

            if (state == null) return;

            state.IsPanning = false;
            itemsControl.Cursor = Cursors.Arrow;
            itemsControl.ClearValue(PanStateProperty);
        }

        private static WpfCanvas? FindCanvas(ItemsControl itemsControl)
        {
            try
            {
                if (itemsControl.ItemsPanel == null) return null;

                // Find the Canvas panel within the ItemsControl
                for (int i = 0; i < VisualTreeHelper.GetChildrenCount(itemsControl); i++)
                {
                    var child = VisualTreeHelper.GetChild(itemsControl, i);
                    if (child is WpfCanvas canvas)
                        return canvas;

                    // Search recursively
                    var found = FindCanvasRecursive(child);
                    if (found != null)
                        return found;
                }
            }
            catch (InvalidOperationException)
            {
                // Visual tree may not be ready yet
            }
            return null;
        }

        private static WpfCanvas? FindCanvasRecursive(DependencyObject parent)
        {
            try
            {
                for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
                {
                    var child = VisualTreeHelper.GetChild(parent, i);
                    if (child is WpfCanvas canvas)
                        return canvas;

                    var found = FindCanvasRecursive(child);
                    if (found != null)
                        return found;
                }
            }
            catch (InvalidOperationException)
            {
                // Visual tree may not be ready yet
            }
            return null;
        }

        private static ItemsControl? FindItemsControl(DependencyObject child)
        {
            try
            {
                var current = VisualTreeHelper.GetParent(child);
                while (current != null)
                {
                    if (current is ItemsControl ic)
                        return ic;
                    current = VisualTreeHelper.GetParent(current);
                }
            }
            catch (InvalidOperationException)
            {
                // Element may not be in visual tree
            }
            return null;
        }
    }
}
