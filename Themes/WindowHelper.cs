using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using System.IO;

namespace Embarch.Themes
{
    public static class WindowHelper
    {
        public static void MinimizeWindow(object sender, RoutedEventArgs e)
        {
            var window = Window.GetWindow((DependencyObject)sender);
            if (window != null) window.WindowState = WindowState.Minimized;
        }

        public static void MaximizeRestoreWindow(object sender, RoutedEventArgs e)
        {
            var window = Window.GetWindow((DependencyObject)sender);
            if (window != null) window.WindowState = window.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        }

        public static void CloseWindow(object sender, RoutedEventArgs e)
        {
            var window = Window.GetWindow((DependencyObject)sender);
            window?.Close();
        }

        public static readonly DependencyProperty EnableWindowDragProperty =
            DependencyProperty.RegisterAttached(
                "EnableWindowDrag",
                typeof(bool),
                typeof(WindowHelper),
                new PropertyMetadata(false, OnEnableWindowDragChanged));

        // Attached flag to ensure we only apply work-area constraints once per Window
        private static readonly DependencyProperty WorkAreaAppliedProperty =
            DependencyProperty.RegisterAttached(
                "WorkAreaApplied",
                typeof(bool),
                typeof(WindowHelper),
                new PropertyMetadata(false));

        public static void SetEnableWindowDrag(DependencyObject element, bool value) => element.SetValue(EnableWindowDragProperty, value);
        public static bool GetEnableWindowDrag(DependencyObject element) => (bool)element.GetValue(EnableWindowDragProperty);

        private static void OnEnableWindowDragChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is UIElement ui)
            {
                if ((bool)e.NewValue)
                {
                    ui.PreviewMouseLeftButtonDown += Ui_PreviewMouseLeftButtonDown_ForDrag;
                    if (Window.GetWindow(ui) is Window wnd) ApplyWorkAreaConstraints(wnd);
                    else if (ui is FrameworkElement fe)
                    {
                        RoutedEventHandler? onLoaded = null;
                        onLoaded = (s, args) =>
                        {
                            fe.Loaded -= onLoaded;
                            if (Window.GetWindow(fe) is Window loadedWnd) ApplyWorkAreaConstraints(loadedWnd);
                        };
                        fe.Loaded += onLoaded;
                    }
                }
                else
                {
                    ui.PreviewMouseLeftButtonDown -= Ui_PreviewMouseLeftButtonDown_ForDrag;
                }
            }
        }

        private static void Ui_PreviewMouseLeftButtonDown_ForDrag(object? sender, MouseButtonEventArgs e)
        {
            if (sender is not DependencyObject boundary) return;
            var window = Window.GetWindow(boundary);
            if (window == null) return;
            if (e.Handled) return;
            if (e.OriginalSource is DependencyObject source && IsClickOnInteractiveControl(source, boundary)) return;

            if (e.ClickCount == 2)
            {
                window.WindowState = window.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
                e.Handled = true;
                return;
            }

            try
            {
                if (window.WindowState == WindowState.Maximized)
                {
                    var relative = e.GetPosition(window);
                    var screenPoint = window.PointToScreen(relative);
                    var restore = window.RestoreBounds;

                    double relX = window.ActualWidth > 0 ? relative.X / window.ActualWidth : 0.5;
                    double relY = window.ActualHeight > 0 ? relative.Y / window.ActualHeight : 0.0;

                    var transform = PresentationSource.FromVisual(window)?.CompositionTarget?.TransformFromDevice;
                    Point screenPointDip = screenPoint;
                    if (transform.HasValue) screenPointDip = transform.Value.Transform(screenPoint);

                    double newLeft = screenPointDip.X - relX * restore.Width;
                    double newTop = screenPointDip.Y - relY * restore.Height;

                    window.WindowState = WindowState.Normal;
                    if (!double.IsNaN(newLeft) && !double.IsInfinity(newLeft)) window.Left = newLeft;
                    if (!double.IsNaN(newTop) && !double.IsInfinity(newTop)) window.Top = newTop;

                    window.Dispatcher.BeginInvoke(() => { try { window.DragMove(); } catch { } });
                    e.Handled = true;
                    return;
                }

                window.DragMove();
            }
            catch { }
        }

        private static bool IsClickOnInteractiveControl(DependencyObject start, DependencyObject boundary)
        {
            try
            {
                var current = start;
                while (current != null && current != boundary)
                {
                    if (current is System.Windows.Controls.Primitives.ButtonBase) return true;
                    if (current is System.Windows.Controls.Primitives.Thumb) return true;
                    if (current is System.Windows.Controls.Primitives.ToggleButton) return true;
                    if (current is System.Windows.Controls.Primitives.TextBoxBase) return true;
                    if (current is System.Windows.Documents.Hyperlink) return true;
                    if (current is System.Windows.Controls.Primitives.RangeBase) return true;
                    if (current is System.Windows.Controls.MenuItem) return true;
                    current = VisualTreeHelper.GetParent(current);
                }
                if (current == null) return true;
            }
            catch { }
            return false;
        }

        private static void ApplyWorkAreaConstraints(Window window)
        {
            if (window == null) return;

            // Ensure we only apply constraints and hook handlers once per Window instance
            try
            {
                if ((bool)window.GetValue(WorkAreaAppliedProperty)) return;
                window.SetValue(WorkAreaAppliedProperty, true);
            }
            catch
            {
                // If anything goes wrong with attached property access, continue but risk duplicate handlers
            }

            // Get HWND and monitor info
            var hwnd = new System.Windows.Interop.WindowInteropHelper(window).Handle;
            IntPtr hMon = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST);

            MONITORINFO mi = new MONITORINFO();
            mi.cbSize = Marshal.SizeOf(typeof(MONITORINFO));
            if (!GetMonitorInfo(hMon, ref mi)) return;

            // compute DPI
            var ps = PresentationSource.FromVisual(window);
            double dpiX = 1.0, dpiY = 1.0;
            if (ps?.CompositionTarget != null)
            {
                var m = ps.CompositionTarget.TransformToDevice;
                dpiX = m.M11; dpiY = m.M22;
            }

            double workLeft = mi.rcWork.left / Math.Max(1.0, dpiX);
            double workTop = mi.rcWork.top / Math.Max(1.0, dpiY);
            double workWidth = (mi.rcWork.right - mi.rcWork.left) / Math.Max(1.0, dpiX);
            double workHeight = (mi.rcWork.bottom - mi.rcWork.top) / Math.Max(1.0, dpiY);

            double extra = 1.0;
            if (ps?.CompositionTarget != null)
            {
                var m = ps.CompositionTarget.TransformToDevice;
                if (m.M11 > 0) extra = Math.Max(extra, 1.0 / m.M11);
                if (m.M22 > 0) extra = Math.Max(extra, 1.0 / m.M22);
            }

            window.MaxWidth = workWidth + extra;
            window.MaxHeight = workHeight + extra;

            void OnStateChanged(object? s, EventArgs ea)
            {
                if (window.WindowState != WindowState.Maximized) return;
                try
                {
                    RECT wndRect = new RECT();
                    GetWindowRect(hwnd, out wndRect);

                    int clientWidthPx = mi.rcWork.right - mi.rcWork.left;
                    int clientHeightPx = mi.rcWork.bottom - mi.rcWork.top;

                    uint flags = SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED;

                    bool positioned = false;
                    try
                    {
                        if (GetClientRect(hwnd, out RECT clientRect))
                        {
                            POINT clientTL = new POINT { x = clientRect.left, y = clientRect.top };
                            POINT clientBR = new POINT { x = clientRect.right, y = clientRect.bottom };
                            if (ClientToScreen(hwnd, ref clientTL) && ClientToScreen(hwnd, ref clientBR))
                            {
                                int leftInset = clientTL.x - wndRect.left;
                                int topInset = clientTL.y - wndRect.top;
                                int rightInset = wndRect.right - clientBR.x;
                                int bottomInset = wndRect.bottom - clientBR.y;

                                int outerLeft = mi.rcWork.left - leftInset;
                                int outerTop = mi.rcWork.top - topInset;
                                int outerWidth = (mi.rcWork.right - mi.rcWork.left) + leftInset + rightInset;
                                int outerHeight = (mi.rcWork.bottom - mi.rcWork.top) + topInset + bottomInset;

                                SetWindowPos(hwnd, HWND_TOP, outerLeft, outerTop, outerWidth, outerHeight, flags);
                                positioned = true;

                                try
                                {
                                    var psSync = PresentationSource.FromVisual(window);
                                    if (psSync?.CompositionTarget != null)
                                    {
                                        var toDips = psSync.CompositionTarget.TransformFromDevice;
                                        var dip = toDips.Transform(new Point(outerLeft, outerTop));
                                        window.Left = dip.X; window.Top = dip.Y;
                                    }
                                    else
                                    {
                                        window.Left = outerLeft; window.Top = outerTop;
                                    }
                                }
                                catch { }
                            }
                        }
                    }
                    catch { }

                    if (!positioned)
                    {
                        int leftPx = mi.rcWork.left;
                        int topPx = mi.rcWork.top;
                        int widthPx = clientWidthPx;
                        int heightPx = clientHeightPx;
                        SetWindowPos(hwnd, HWND_TOP, leftPx, topPx, widthPx, heightPx, flags);
                        try
                        {
                            var psSync2 = PresentationSource.FromVisual(window);
                            if (psSync2?.CompositionTarget != null)
                            {
                                var toDips2 = psSync2.CompositionTarget.TransformFromDevice;
                                var dip2 = toDips2.Transform(new Point(leftPx, topPx));
                                window.Left = dip2.X; window.Top = dip2.Y;
                            }
                            else
                            {
                                window.Left = leftPx; window.Top = topPx;
                            }
                        }
                        catch { }
                    }
                }
                catch { }
            }

            window.StateChanged += OnStateChanged;

            // If the window is already maximized when we hook the handler, run the handler once
            // as early as possible (before the window is first shown). Use SourceInitialized which
            // fires after the HWND is created but before the window is displayed.
            //if (!window.IsSourceInitialized)
            {
                // Determine if the HWND already exists by checking HwndSource. If not, attach to SourceInitialized.
                try
                {
                    var hs = System.Windows.Interop.HwndSource.FromHwnd(hwnd);
                    if (hs == null)
                    {
                        void onSourceInit(object? s, EventArgs ea)
                        {
                            window.SourceInitialized -= onSourceInit;
                            try { OnStateChanged(window, EventArgs.Empty); } catch { }
                        }

                        window.SourceInitialized += onSourceInit;
                    }
                    else
                    {
                        // Already have HWND; run early on dispatcher to avoid visible flicker
                        try { window.Dispatcher.BeginInvoke((Action)(() => { try { OnStateChanged(window, EventArgs.Empty); } catch { } }), DispatcherPriority.Send); } catch { }
                    }
                }
                catch
                {
                    // Fallback: subscribe to SourceInitialized
                    void onSourceInitFallback(object? s, EventArgs ea)
                    {
                        window.SourceInitialized -= onSourceInitFallback;
                        try { OnStateChanged(window, EventArgs.Empty); } catch { }
                    }
                    window.SourceInitialized += onSourceInitFallback;
                }
            }

             // re-evaluate on system changes
             SystemParameters.StaticPropertyChanged += (s, e) =>
             {
                window.Dispatcher.BeginInvoke((Action)(() =>
                {
                    try
                    {
                        IntPtr hMon2 = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST);
                        MONITORINFO mi2 = new MONITORINFO(); mi2.cbSize = Marshal.SizeOf(typeof(MONITORINFO));
                        if (GetMonitorInfo(hMon2, ref mi2))
                        {
                            var ps2 = PresentationSource.FromVisual(window);
                            double dx = 1.0, dy = 1.0;
                            if (ps2?.CompositionTarget != null)
                            {
                                var m2 = ps2.CompositionTarget.TransformToDevice;
                                dx = m2.M11; dy = m2.M22;
                            }

                            double w = (mi2.rcWork.right - mi2.rcWork.left) / Math.Max(1.0, dx);
                            double h = (mi2.rcWork.bottom - mi2.rcWork.top) / Math.Max(1.0, dy);

                            double ex = 1.0;
                            if (ps2?.CompositionTarget != null)
                            {
                                var m3 = ps2.CompositionTarget.TransformToDevice;
                                if (m3.M11 > 0) ex = Math.Max(ex, 1.0 / m3.M11);
                                if (m3.M22 > 0) ex = Math.Max(ex, 1.0 / m3.M22);
                            }

                            window.MaxWidth = w + ex; window.MaxHeight = h + ex;

                            if (window.WindowState == WindowState.Maximized)
                            {
                                try
                                {
                                    int clientWidthPx2 = mi2.rcWork.right - mi2.rcWork.left;
                                    int clientHeightPx2 = mi2.rcWork.bottom - mi2.rcWork.top;

                                    uint flags2 = SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED;

                                    bool positioned2 = false;
                                    try
                                    {
                                        if (GetClientRect(hwnd, out RECT clientRect2))
                                        {
                                            // Get current outer window rect for inset calculation
                                            RECT wndRect2 = new RECT();
                                            try { GetWindowRect(hwnd, out wndRect2); } catch { }

                                            POINT clientTL2 = new POINT { x = clientRect2.left, y = clientRect2.top };
                                            POINT clientBR2 = new POINT { x = clientRect2.right, y = clientRect2.bottom };
                                            if (ClientToScreen(hwnd, ref clientTL2) && ClientToScreen(hwnd, ref clientBR2))
                                            {
                                                int leftInset2 = clientTL2.x - wndRect2.left;
                                                int topInset2 = clientTL2.y - wndRect2.top;
                                                int rightInset2 = wndRect2.right - clientBR2.x;
                                                int bottomInset2 = wndRect2.bottom - clientBR2.y;

                                                int outerLeft2 = mi2.rcWork.left - leftInset2;
                                                int outerTop2 = mi2.rcWork.top - topInset2;
                                                int outerWidth2 = (mi2.rcWork.right - mi2.rcWork.left) + leftInset2 + rightInset2;
                                                int outerHeight2 = (mi2.rcWork.bottom - mi2.rcWork.top) + topInset2 + bottomInset2;

                                                SetWindowPos(hwnd, HWND_TOP, outerLeft2, outerTop2, outerWidth2, outerHeight2, flags2);
                                                positioned2 = true;
                                            }
                                        }
                                    }
                                    catch { }

                                    if (!positioned2)
                                    {
                                        int leftPx2 = mi2.rcWork.left; int topPx2 = mi2.rcWork.top; int widthPx2 = clientWidthPx2; int heightPx2 = clientHeightPx2;
                                        SetWindowPos(hwnd, HWND_TOP, leftPx2, topPx2, widthPx2, heightPx2, flags2);
                                    }
                                }
                                catch { }
                            }
                        }
                    }
                    catch { }
                }));
            };
        }

        // P/Invoke and helper structs
        private const uint MONITOR_DEFAULTTONEAREST = 2;

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint dwFlags);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private struct MONITORINFO
        {
            public int cbSize;
            public RECT rcMonitor;
            public RECT rcWork;
            public uint dwFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string szDevice;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int left; public int top; public int right; public int bottom; }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        private const int DWMWA_EXTENDED_FRAME_BOUNDS = 9;
        [DllImport("dwmapi.dll")]
        private static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out RECT pvAttribute, int cbAttribute);

        private const int SM_CXFRAME = 32;
        private const int SM_CYFRAME = 33;
        private const int SM_CXPADDEDBORDER = 92;
        private const int SM_CYCAPTION = 4;

        [DllImport("user32.dll")]
        private static extern int GetSystemMetrics(int nIndex);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool GetClientRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool ClientToScreen(IntPtr hWnd, ref POINT lpPoint);

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT { public int x; public int y; }

        private static readonly IntPtr HWND_TOP = IntPtr.Zero;
        private const uint SWP_NOZORDER = 0x0004;
        private const uint SWP_NOACTIVATE = 0x0010;
        private const uint SWP_FRAMECHANGED = 0x0020;

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
    }
}
