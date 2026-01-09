using CommunityToolkit.Mvvm.Input;
using System.Windows;
using System.Windows.Input;

namespace Embarch.Themes
{
    public enum AppTheme
    {
        Dark,
        Light
    }

    public static class ThemeManager
    {
        private const string DarkThemeUri = "pack://application:,,,/Themes/DarkTheme.xaml";
        private const string LightThemeUri = "pack://application:,,,/Themes/LightTheme.xaml";

        public static AppTheme CurrentTheme { get; private set; } = AppTheme.Dark;

        public static void ApplyTheme(AppTheme theme)
        {
            CurrentTheme = theme;

            var themeUri = theme == AppTheme.Dark ? DarkThemeUri : LightThemeUri;

            var existingTheme = Application.Current.Resources.MergedDictionaries
                .FirstOrDefault(d => d.Source?.ToString().Contains("Theme.xaml") == true);

            if (existingTheme != null)
            {
                Application.Current.Resources.MergedDictionaries.Remove(existingTheme);
            }

            var newTheme = new ResourceDictionary { Source = new Uri(themeUri) };
            Application.Current.Resources.MergedDictionaries.Add(newTheme);
        }

        // ICommand properties for XAML bindings
        private static readonly RelayCommand _setDarkThemeCommand = new RelayCommand(() => ApplyTheme(AppTheme.Dark));
        private static readonly RelayCommand _setLightThemeCommand = new RelayCommand(() => ApplyTheme(AppTheme.Light));

        public static ICommand SetDarkThemeCommand => _setDarkThemeCommand;
        public static ICommand SetLightThemeCommand => _setLightThemeCommand;
    }
}
