using CommunityToolkit.Mvvm.Input;
using System.Windows;
using System.Windows.Input;

namespace Embarch.Themes
{
    public static class WindowCommands
    {
        public static readonly ICommand MinimizeWindowCommand = new RelayCommand<object?>(
            p =>
            {
                var w = p as Window ?? (p as DependencyObject is DependencyObject d ? Window.GetWindow(d) : null);
                if (w != null)
                    SystemCommands.MinimizeWindow(w);
            },
            p =>
            {
                var w = p as Window ?? (p as DependencyObject is DependencyObject d ? Window.GetWindow(d) : null);
                return w != null && w.ResizeMode != ResizeMode.NoResize;
            });

        public static readonly ICommand MaximizeRestoreWindowCommand = new RelayCommand<object?>(
            p =>
            {
                var w = p as Window ?? (p as DependencyObject is DependencyObject d ? Window.GetWindow(d) : null);
                if (w == null) return;
                if (w.WindowState == WindowState.Maximized)
                    SystemCommands.RestoreWindow(w);
                else
                    SystemCommands.MaximizeWindow(w);
            },
            p =>
            {
                var w = p as Window ?? (p as DependencyObject is DependencyObject d ? Window.GetWindow(d) : null);
                return w != null && w.ResizeMode != ResizeMode.NoResize;
            });

        public static readonly ICommand CloseWindowCommand = new RelayCommand<object?>(
            p =>
            {
                var w = p as Window ?? (p as DependencyObject is DependencyObject d ? Window.GetWindow(d) : null);
                if (w != null)
                    SystemCommands.CloseWindow(w);
            },
            p => p is Window or DependencyObject);
    }
}
