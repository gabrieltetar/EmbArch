using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using Embarch.Core.Analysis;

namespace Embarch.Shared.Converters
{
    public class FolderFamilyToBadgeColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is EmbFamily family)
            {
                return family switch
                {
                    EmbFamily.Application => new SolidColorBrush(Color.FromRgb(0, 120, 215)),
                    EmbFamily.Middlewares => new SolidColorBrush(Color.FromRgb(16, 124, 16)),
                    EmbFamily.Drivers => new SolidColorBrush(Color.FromRgb(232, 17, 35)),
                    EmbFamily.Other => Brushes.Transparent,
                    _ => Brushes.Transparent
                };
            }
            return Brushes.Transparent;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
