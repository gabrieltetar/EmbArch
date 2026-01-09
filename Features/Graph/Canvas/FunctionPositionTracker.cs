using Embarch.Features.Graph.Canvas.Elements;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Embarch.Features.Graph.Canvas
{
    public static class FunctionPositionTracker
    {
        public static readonly DependencyProperty IsEnabledProperty =
            DependencyProperty.RegisterAttached(
                "IsEnabled",
                typeof(bool),
                typeof(FunctionPositionTracker),
                new PropertyMetadata(false, OnIsEnabledChanged));

        public static void SetIsEnabled(UIElement element, bool value) => element.SetValue(IsEnabledProperty, value);
        public static bool GetIsEnabled(UIElement element) => (bool)element.GetValue(IsEnabledProperty);

        private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is FrameworkElement fe)
            {
                if ((bool)e.NewValue)
                {
                    fe.Loaded += OnElementLoaded;
                    fe.SizeChanged += OnSizeChanged;
                    fe.LayoutUpdated += OnLayoutUpdated;
                }
                else
                {
                    fe.Loaded -= OnElementLoaded;
                    fe.SizeChanged -= OnSizeChanged;
                    fe.LayoutUpdated -= OnLayoutUpdated;
                }
            }
        }

        private static void OnElementLoaded(object sender, RoutedEventArgs e)
        {
            UpdatePosition(sender as FrameworkElement);
        }

        private static void OnSizeChanged(object sender, SizeChangedEventArgs e)
        {
            UpdatePosition(sender as FrameworkElement);
        }

        private static void OnLayoutUpdated(object? sender, EventArgs e)
        {
            UpdatePosition(sender as FrameworkElement);
        }

        private static void UpdatePosition(FrameworkElement? element)
        {
            if (element?.DataContext is not FunctionElement functionElement)
                return;

            if (!element.IsLoaded)
                return;

            if (double.IsNaN(element.ActualWidth) || double.IsNaN(element.ActualHeight) ||
                element.ActualWidth <= 0 || element.ActualHeight <= 0)
                return;

            try
            {
                var parent = VisualTreeHelper.GetParent(element);
                DependencyObject? stackPanel = null;

                while (parent != null)
                {
                    if (parent is StackPanel sp)
                    {
                        stackPanel = sp;
                        break;
                    }
                    parent = VisualTreeHelper.GetParent(parent);
                }

                if (stackPanel == null)
                    return;

                var canvasElement = FindCanvasAncestor(element);
                if (canvasElement == null)
                    return;

                var transformToStackPanel = element.TransformToAncestor((Visual)stackPanel);
                var positionInStackPanel = transformToStackPanel.Transform(new Point(0, 0));

                // Get the actual position of the function element's center in canvas coordinates
                var transformToCanvas = element.TransformToAncestor(canvasElement);
                var centerY = transformToCanvas.Transform(new Point(0, element.ActualHeight / 2)).Y;

                var parentClass = functionElement.GetParentClass();
                if (parentClass != null)
                {
                    var classRight = parentClass.X + parentClass.Width;

                    // Calculate the offset from the parent class's Y position to this function's center Y
                    // This is the value we need to store so we can recalculate when the class moves
                    var offsetYFromClassTop = centerY - parentClass.Y;

                    bool hasChanged =
                        Math.Abs(functionElement.RelativeY - positionInStackPanel.Y) > 0.5 ||
                        Math.Abs(functionElement.Width - element.ActualWidth) > 0.5 ||
                        Math.Abs(functionElement.Height - element.ActualHeight) > 0.5 ||
                        Math.Abs(functionElement.OffsetYFromClassTop - offsetYFromClassTop) > 0.5 ||
                        Math.Abs(functionElement.LeftAnchorX - parentClass.X) > 0.5 ||
                        Math.Abs(functionElement.LeftAnchorY - centerY) > 0.5 ||
                        Math.Abs(functionElement.RightAnchorX - classRight) > 0.5 ||
                        Math.Abs(functionElement.RightAnchorY - centerY) > 0.5;

                    if (hasChanged)
                    {
                        functionElement.RelativeY = positionInStackPanel.Y;
                        functionElement.Width = element.ActualWidth;
                        functionElement.Height = element.ActualHeight;
                        functionElement.OffsetYFromClassTop = offsetYFromClassTop;
                        functionElement.LeftAnchorX = parentClass.X;
                        functionElement.LeftAnchorY = centerY;
                        functionElement.RightAnchorX = classRight;
                        functionElement.RightAnchorY = centerY;
                    }
                }
            }
            catch (InvalidOperationException)
            {
            }
            catch (Exception)
            {
            }
        }

        private static System.Windows.Controls.Canvas? FindCanvasAncestor(DependencyObject element)
        {
            var parent = VisualTreeHelper.GetParent(element);
            while (parent != null)
            {
                if (parent is System.Windows.Controls.Canvas canvas)
                    return canvas;
                parent = VisualTreeHelper.GetParent(parent);
            }
            return null;
        }
    }
}
