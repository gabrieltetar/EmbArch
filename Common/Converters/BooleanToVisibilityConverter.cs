using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace Embarch.Common.Converters
{
    /// <summary>
    /// Converts Boolean values to Visibility enum values.
    /// By default, true = Visible, false = Collapsed.
    /// Set Invert to true for reverse behavior.
    /// </summary>
    public class BooleanToVisibilityConverter : IValueConverter
    {
        /// <summary>
        /// Set to true to invert the conversion (true = Collapsed, false = Visible)
        /// </summary>
        public bool Invert { get; set; }

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            bool boolValue = value is bool b && b;

            if (Invert)
            {
                return boolValue ? Visibility.Collapsed : Visibility.Visible;
            }
            else
            {
                return boolValue ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is Visibility visibility)
            {
                bool result = visibility == Visibility.Visible;
                return Invert ? !result : result;
            }
            return false;
        }
    }
}
