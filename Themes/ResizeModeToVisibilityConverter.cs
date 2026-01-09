using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace Embarch.Themes
{
    [ValueConversion(typeof(ResizeMode), typeof(Visibility))]
    internal class ResizeModeToVisibilityConverterInternal : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (!(value is ResizeMode resizeMode))
                return Visibility.Visible;

            var param = (parameter as string) ?? string.Empty;
            switch (param.ToLowerInvariant())
            {
                case "minimize":
                    // Minimize visible for any ResizeMode except NoResize
                    return resizeMode == ResizeMode.NoResize ? Visibility.Collapsed : Visibility.Visible;
                case "maximize":
                    // Maximize visible only when window can be resized
                    return (resizeMode == ResizeMode.CanResize || resizeMode == ResizeMode.CanResizeWithGrip)
                        ? Visibility.Visible
                        : Visibility.Collapsed;
                default:
                    return Visibility.Visible;
            }
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }

    // Public wrapper for XAML instantiation. Delegates to the internal implementation.
    public class ResizeModeToVisibilityConverter : IValueConverter
    {
        private static readonly ResizeModeToVisibilityConverterInternal impl = new ResizeModeToVisibilityConverterInternal();

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return impl.Convert(value, targetType, parameter, culture);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return impl.ConvertBack(value, targetType, parameter, culture);
        }
    }
}
