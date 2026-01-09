using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using WpfCanvas = System.Windows.Controls.Canvas;

namespace Embarch.Features.Graph.Canvas
{
    /// <summary>
    /// Attached behavior that enables mouse wheel zooming by scaling the entire canvas.
    /// When enabled, scrolling the mouse wheel will zoom the canvas in/out.
    /// Works in conjunction with CanvasPan for a complete pan and zoom experience.
    /// /// </summary>
    public static class CanvasZoom
    {
        public static readonly DependencyProperty IsEnabledProperty =
            DependencyProperty.RegisterAttached(
                "IsEnabled",
                typeof(bool),
                typeof(CanvasZoom),
                new PropertyMetadata(false, OnIsEnabledChanged));

        public static void SetIsEnabled(UIElement element, bool value) => element.SetValue(IsEnabledProperty, value);
        public static bool GetIsEnabled(UIElement element) => (bool)element.GetValue(IsEnabledProperty);

        public static readonly DependencyProperty MinZoomProperty =
            DependencyProperty.RegisterAttached(
                "MinZoom",
                typeof(double),
                typeof(CanvasZoom),
                new PropertyMetadata(0.1));

        public static void SetMinZoom(UIElement element, double value) => element.SetValue(MinZoomProperty, value);
        public static double GetMinZoom(UIElement element) => (double)element.GetValue(MinZoomProperty);

        public static readonly DependencyProperty MaxZoomProperty =
            DependencyProperty.RegisterAttached(
                "MaxZoom",
                typeof(double),
                typeof(CanvasZoom),
                new PropertyMetadata(5.0));

        public static void SetMaxZoom(UIElement element, double value) => element.SetValue(MaxZoomProperty, value);
        public static double GetMaxZoom(UIElement element) => (double)element.GetValue(MaxZoomProperty);

        public static readonly DependencyProperty ZoomSpeedProperty =
            DependencyProperty.RegisterAttached(
                "ZoomSpeed",
                typeof(double),
                typeof(CanvasZoom),
                new PropertyMetadata(0.1));

        public static void SetZoomSpeed(UIElement element, double value) => element.SetValue(ZoomSpeedProperty, value);
        public static double GetZoomSpeed(UIElement element) => (double)element.GetValue(ZoomSpeedProperty);

        public static readonly DependencyProperty CurrentZoomProperty =
            DependencyProperty.RegisterAttached(
                "CurrentZoom",
                typeof(double),
                typeof(CanvasZoom),
                new PropertyMetadata(1.0, OnCurrentZoomChanged));

        public static void SetCurrentZoom(UIElement element, double value) => element.SetValue(CurrentZoomProperty, value);
        public static double GetCurrentZoom(UIElement element) => (double)element.GetValue(CurrentZoomProperty);

        private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ItemsControl itemsControl)
            {
                if ((bool)e.NewValue)
                {
                    itemsControl.PreviewMouseWheel += ItemsControl_PreviewMouseWheel;
                    itemsControl.Loaded += ItemsControl_Loaded;
                }
                else
                {
                    itemsControl.PreviewMouseWheel -= ItemsControl_PreviewMouseWheel;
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

        private static void OnCurrentZoomChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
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

                // Get zoom/pan from the ItemsControl that owns this canvas
                var itemsControl = FindItemsControl(canvas);
                if (itemsControl == null) return;

                var zoom = GetCurrentZoom(itemsControl);
                var panOffset = CanvasPan.GetPanOffset(itemsControl);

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

        private static void ItemsControl_PreviewMouseWheel(object? sender, MouseWheelEventArgs e)
        {
            if (sender is not ItemsControl itemsControl) return;

            var canvas = FindCanvas(itemsControl);
            if (canvas == null) return;

            double minZoom = GetMinZoom(itemsControl);
            double maxZoom = GetMaxZoom(itemsControl);
            double zoomSpeed = GetZoomSpeed(itemsControl);
            double currentZoom = GetCurrentZoom(itemsControl);

            double zoomFactor = e.Delta > 0 ? (1.0 + zoomSpeed) : (1.0 - zoomSpeed);
            double newZoom = currentZoom * zoomFactor;

            newZoom = Math.Max(minZoom, Math.Min(maxZoom, newZoom));

            if (Math.Abs(newZoom - currentZoom) < 0.001)
            {
                e.Handled = true;
                return;
            }

            // Get position relative to ItemsControl for zoom calculation
            var mousePos = e.GetPosition(itemsControl);
            var panOffset = CanvasPan.GetPanOffset(itemsControl);

            // Calculate the logical position under the mouse before zoom
            double logicalX = (mousePos.X - panOffset.X) / currentZoom;
            double logicalY = (mousePos.Y - panOffset.Y) / currentZoom;

            // Calculate new pan offset to keep the logical position under the mouse
            double newPanX = mousePos.X - logicalX * newZoom;
            double newPanY = mousePos.Y - logicalY * newZoom;

            SetCurrentZoom(itemsControl, newZoom);
            CanvasPan.SetPanOffset(itemsControl, new Point(newPanX, newPanY));

            e.Handled = true;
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
