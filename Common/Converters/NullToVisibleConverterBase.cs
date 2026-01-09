using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace Embarch.Common.Converters
{
    public class NullToVisibleConverterBase : IValueConverter
    {
        // Set this in XAML resource to invert the behavior, e.g.:
        // <local:NullToVisibleConverterBase x:Key="NullToCollapsedConverter" Invert="True"/>
        public bool Invert { get; set; }

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            bool invert = Invert || parameter?.ToString() == "Invert";
            bool isNull = value == null;

            if (invert)
            {
                return isNull ? Visibility.Collapsed : Visibility.Visible;
            }
            else
            {
                return isNull ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
            throw new NotImplementedException();
    }
}