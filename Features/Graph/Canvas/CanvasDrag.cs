using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using WpfCanvas = System.Windows.Controls.Canvas;

namespace Embarch.Features.Graph.Canvas
{
    /// <summary>
    /// Attached behavior that makes UIElements draggable on a parent Canvas by updating
    /// the DataContext's X and Y properties (if it implements ICanvasPosition).
    /// The Canvas.Left/Top attached properties are updated via binding.
    /// Accounts for canvas transform (zoom/pan applied to the canvas itself).
    /// </summary>
    public static class CanvasDrag
    {
        public static readonly DependencyProperty IsDraggableProperty =
            DependencyProperty.RegisterAttached(
                "IsDraggable",
                typeof(bool),
                typeof(CanvasDrag),
                new PropertyMetadata(false, OnIsDraggableChanged));

        public static void SetIsDraggable(UIElement element, bool value) => element.SetValue(IsDraggableProperty, value);
        public static bool GetIsDraggable(UIElement element) => (bool)element.GetValue(IsDraggableProperty);

        private static readonly DependencyProperty DragStateProperty =
            DependencyProperty.RegisterAttached("DragState", typeof(DragState), typeof(CanvasDrag), new PropertyMetadata(null));

        private class DragState
        {
            public bool IsDragging;
            public Point StartMouse;
            public double StartX;
            public double StartY;
            public WpfCanvas? ParentCanvas;
            public ICanvasPosition? CanvasPosition;
        }

        private static void OnIsDraggableChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is UIElement ui)
            {
                if ((bool)e.NewValue)
                {
                    ui.PreviewMouseLeftButtonDown += OnMouseDown;
                    ui.PreviewMouseMove += OnMouseMove;
                    ui.PreviewMouseLeftButtonUp += OnMouseUp;
                    ui.LostMouseCapture += OnLostMouseCapture;
                }
                else
                {
                    ui.PreviewMouseLeftButtonDown -= OnMouseDown;
                    ui.PreviewMouseMove -= OnMouseMove;
                    ui.PreviewMouseLeftButtonUp -= OnMouseUp;
                    ui.LostMouseCapture -= OnLostMouseCapture;
                }
            }
        }

        private static void OnMouseDown(object? sender, MouseButtonEventArgs e)
        {
            if (sender is not UIElement ui) return;

            // Don't start drag if clicking on a nested selectable element (like a function inside a class)
            if (e.OriginalSource is DependencyObject source && IsClickOnNestedSelectable(ui, source))
            {
                // Let the nested selectable handle the click instead
                return;
            }

            var canvas = FindParentCanvas(ui);
            if (canvas == null) return;

            if (ui is not FrameworkElement fe || fe.DataContext is not ICanvasPosition canvasPos)
                return;

            ui.CaptureMouse();

            // Get mouse position in canvas logical coordinates (untransformed)
            var logicalPos = GetCanvasLogicalPosition(e, canvas);

            var state = new DragState
            {
                IsDragging = true,
                StartMouse = logicalPos,
                StartX = canvasPos.X,
                StartY = canvasPos.Y,
                ParentCanvas = canvas,
                CanvasPosition = canvasPos
            };

            ui.SetValue(DragStateProperty, state);
            e.Handled = true;
        }

        private static void OnMouseMove(object? sender, MouseEventArgs e)
        {
            if (sender is not UIElement ui) return;
            var state = ui.GetValue(DragStateProperty) as DragState;
            if (state == null || !state.IsDragging || state.CanvasPosition == null) return;

            var canvas = state.ParentCanvas;
            if (canvas == null) return;

            // Get mouse position in canvas logical coordinates (untransformed)
            var logicalPos = GetCanvasLogicalPosition(e, canvas);

            var dx = logicalPos.X - state.StartMouse.X;
            var dy = logicalPos.Y - state.StartMouse.Y;

            state.CanvasPosition.X = state.StartX + dx;
            state.CanvasPosition.Y = state.StartY + dy;

            e.Handled = true;
        }

        private static void OnMouseUp(object? sender, MouseButtonEventArgs e)
        {
            if (sender is not UIElement ui) return;
            var state = ui.GetValue(DragStateProperty) as DragState;
            if (state == null) return;

            state.IsDragging = false;
            ui.ReleaseMouseCapture();
            ui.ClearValue(DragStateProperty);
            e.Handled = true;
        }

        private static void OnLostMouseCapture(object? sender, MouseEventArgs e)
        {
            if (sender is not UIElement ui) return;
            var state = ui.GetValue(DragStateProperty) as DragState;
            if (state == null) return;

            state.IsDragging = false;
            ui.ClearValue(DragStateProperty);
        }

        /// <summary>
        /// Gets the mouse position in canvas logical coordinates.
        /// e.GetPosition(canvas) returns coordinates in the canvas's local coordinate system,
        /// which is exactly what we need since Canvas.Left/Top are also in this same coordinate system.
        /// We DON'T apply any transform because the RenderTransform on the canvas doesn't affect
        /// the relationship between mouse coordinates and element positions within the canvas.
        /// </summary>
        private static Point GetCanvasLogicalPosition(MouseEventArgs e, WpfCanvas canvas)
        {
            // Get position directly - this is already in the correct coordinate space
            return e.GetPosition(canvas);
        }

        private static WpfCanvas? FindParentCanvas(DependencyObject start)
        {
            DependencyObject? current = start;
            while (current != null)
            {
                if (current is WpfCanvas c) return c;
                current = VisualTreeHelper.GetParent(current);
            }
            return null;
        }

        /// <summary>
        /// Check if the click is on a nested selectable element (e.g., function inside a class).
        /// Walk up from the original source to the draggable element and see if we hit a selectable.
        /// </summary>
        private static bool IsClickOnNestedSelectable(UIElement draggableElement, DependencyObject clickSource)
        {
            try
            {
                var current = clickSource;
                while (current != null && current != draggableElement)
                {
                    // Check if this element is selectable and is NOT the draggable element itself
                    if (current is FrameworkElement fe &&
                        fe.DataContext is ISelectable &&
                        current != draggableElement)
                    {
                        return true;
                    }
                    current = VisualTreeHelper.GetParent(current);
                }
            }
            catch (InvalidOperationException)
            {
                // Element may not be in visual tree
            }
            return false;
        }
    }
}
