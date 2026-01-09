using System;
using System.Globalization;
using System.Windows.Data;
using Embarch.Core.Analysis;

namespace Embarch.Shared.Converters
{
    public class FolderFamilyToBadgeConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is EmbFamily family)
            {
                return family switch
                {
                    EmbFamily.Application => "A",
                    EmbFamily.Middlewares => "M",
                    EmbFamily.Drivers => "D",
                    EmbFamily.Other => string.Empty,
                    _ => string.Empty
                };
            }
            return string.Empty;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
