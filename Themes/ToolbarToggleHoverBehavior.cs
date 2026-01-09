using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace Embarch.Themes
{
    /// <summary>
    /// Attached behavior for ToggleButtons used in the title bar toolbar.
    /// When enabled, hovering a ToggleButton will open it if another toggle's popup is currently open.
    /// This enables mouse-move switching between open toolbar menus without extra clicks while
    /// preventing menus from opening just by hovering when none is open.
    /// </summary>
    public static class ToolbarToggleHoverBehavior
    {
        public static readonly DependencyProperty EnableHoverProperty =
            DependencyProperty.RegisterAttached(
                "EnableHover",
                typeof(bool),
                typeof(ToolbarToggleHoverBehavior),
                new PropertyMetadata(false, OnEnableHoverChanged));

        public static void SetEnableHover(DependencyObject element, bool value) => element.SetValue(EnableHoverProperty, value);
        public static bool GetEnableHover(DependencyObject element) => (bool)element.GetValue(EnableHoverProperty);

        // Track subscribed popups so we can maintain an accurate "is any popup open" flag
        private static readonly HashSet<Popup> s_subscribedPopups = new();
        // Track toggles that opted into this behavior so we can detect checked state
        private static readonly HashSet<ToggleButton> s_trackedToggles = new();

        private static bool s_anyPopupOpen = false;

        private static void OnEnableHoverChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not ToggleButton tb)
                return;

            if ((bool)e.NewValue)
            {
                tb.MouseEnter += Tb_MouseEnter;

                // Track this toggle and listen for Checked/Unchecked so we know when a menu is open
                if (s_trackedToggles.Add(tb))
                {
                    tb.Checked += TrackedToggle_Checked;
                    tb.Unchecked += TrackedToggle_Unchecked;
                }

                // Find popups in the same window that target this ToggleButton and subscribe to them
                var window = Window.GetWindow(tb);
                if (window != null)
                {
                    foreach (var popup in FindPopupsInWindow(window))
                    {
                        if (ReferenceEquals(popup.PlacementTarget, tb))
                        {
                            SubscribePopup(popup);
                        }
                    }
                }
                else
                {
                    // If toggle is not yet loaded into a Window, attach to Loaded to scan later
                    void OnLoaded(object? s, RoutedEventArgs args)
                    {
                        tb.Loaded -= OnLoaded;
                        var w = Window.GetWindow(tb);
                        if (w == null) return;
                        foreach (var popup in FindPopupsInWindow(w))
                        {
                            if (ReferenceEquals(popup.PlacementTarget, tb))
                                SubscribePopup(popup);
                        }
                    }
                    tb.Loaded += OnLoaded;
                }

                // If this toggle is already checked at enable time, mark that a popup is open
                if (tb.IsChecked == true)
                    s_anyPopupOpen = true;
            }
            else
            {
                tb.MouseEnter -= Tb_MouseEnter;

                // Stop tracking this toggle
                if (s_trackedToggles.Remove(tb))
                {
                    tb.Checked -= TrackedToggle_Checked;
                    tb.Unchecked -= TrackedToggle_Unchecked;
                }

                // We do not remove popup subscriptions here because popups may be shared;
                // leaving subscriptions is safe as they are small and tied to Popup lifetime.
            }
        }

        private static void TrackedToggle_Checked(object? sender, RoutedEventArgs e)
        {
            s_anyPopupOpen = true;
        }

        private static void TrackedToggle_Unchecked(object? sender, RoutedEventArgs e)
        {
            // Recompute: any tracked toggle still checked OR any subscribed popup open
            s_anyPopupOpen = s_trackedToggles.Any(t => t.IsChecked == true) || s_subscribedPopups.Any(p => p.IsOpen);
        }

        private static void SubscribePopup(Popup p)
        {
            if (p == null) return;
            if (s_subscribedPopups.Contains(p)) return;
            s_subscribedPopups.Add(p);
            p.Opened += Popup_Opened;
            p.Closed += Popup_Closed;

            // initialize state in case popup already open
            if (p.IsOpen)
                s_anyPopupOpen = true;
        }

        private static void Popup_Opened(object? sender, System.EventArgs e)
        {
            s_anyPopupOpen = true;
        }

        private static void Popup_Closed(object? sender, System.EventArgs e)
        {
            // Recompute: if any subscribed popup still open, keep flag true
            s_anyPopupOpen = s_trackedToggles.Any(t => t.IsChecked == true) || s_subscribedPopups.Any(p => p.IsOpen);
        }

        private static void Tb_MouseEnter(object? sender, MouseEventArgs e)
        {
            if (sender is not ToggleButton tb)
                return;

            // Only switch menus on hover when there is an open popup (user previously clicked a menu)
            if (!s_anyPopupOpen)
                return;

            // If this toggle is already checked, nothing to do
            if (tb.IsChecked == true)
                return;

            // Uncheck any other tracked toggles so only the hovered menu remains open
            foreach (var other in s_trackedToggles.ToList())
            {
                if (!ReferenceEquals(other, tb) && other.IsChecked == true)
                    other.IsChecked = false;
            }

            // Switch to this toggle (this will open its popup if bound)
            tb.IsChecked = true;
        }

        private static IEnumerable<Popup> FindPopupsInWindow(Window window)
        {
            if (window == null) yield break;

            var seen = new HashSet<DependencyObject>();
            var stack = new Stack<DependencyObject>();
            stack.Push(window);

            while (stack.Count > 0)
            {
                var current = stack.Pop();
                if (current == null) continue;
                if (!seen.Add(current)) continue;

                // Check if current is a Popup
                if (current is Popup popup)
                {
                    yield return popup;
                }

                // Traverse logical children
                foreach (var child in LogicalTreeHelper.GetChildren(current).OfType<object>())
                {
                    if (child is DependencyObject dobj)
                        stack.Push(dobj);
                }

                // Also traverse visual children (covers elements not exposed via logical tree)
                // Only call VisualTreeHelper when current is a Visual or Visual3D to avoid exceptions
                if (current is Visual || current is Visual3D)
                {
                    int count = VisualTreeHelper.GetChildrenCount(current);
                    for (int i = 0; i < count; i++)
                    {
                        var child = VisualTreeHelper.GetChild(current, i);
                        if (child != null)
                            stack.Push(child);
                    }
                }
            }
        }
    }
}
