using Embarch.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using System.Windows;
using System.Windows.Input;

namespace Embarch.Features.Graph.Canvas
{
    /// <summary>
    /// Attached behavior to make template roots selectable and to update selection + z-order.
    /// </summary>
    public static class SelectOnClick
    {
        public static readonly DependencyProperty IsSelectableProperty =
            DependencyProperty.RegisterAttached(
                "IsSelectable",
                typeof(bool),
                typeof(SelectOnClick),
                new PropertyMetadata(false, OnIsSelectableChanged));

        public static void SetIsSelectable(UIElement element, bool value) => element.SetValue(IsSelectableProperty, value);
        public static bool GetIsSelectable(UIElement element) => (bool)element.GetValue(IsSelectableProperty);

        private static void OnIsSelectableChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is UIElement ui)
            {
                if ((bool)e.NewValue)
                {
                    ui.PreviewMouseLeftButtonDown += Ui_PreviewMouseLeftButtonDown;
                }
                else
                {
                    ui.PreviewMouseLeftButtonDown -= Ui_PreviewMouseLeftButtonDown;
                }
            }
        }

        private static void Ui_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is not FrameworkElement fe) return;

            // Get model from DataContext
            if (fe.DataContext is ISelectable selectable)
            {
                bool additive = (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control
                              || (Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift;

                // Get SelectionManager from DI container
                var selectionManager = App.AppHost.Services.GetRequiredService<SelectionManager>();
                selectionManager.Select(selectable, additive);

                // Bring the element to front visually (z-order) within its Canvas
                selectionManager.BringToFront(fe);

                // IMPORTANT: Mark event as handled to prevent bubbling to parent selectable elements
                // This allows nested selectables (like functions inside UML classes) to work correctly
                e.Handled = true;
            }
        }
    }
}