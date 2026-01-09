using Embarch.Features.Graph.Canvas.Elements;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace Embarch.Features.Graph.Converters
{
    /// <summary>
    /// Converts CanvasElementBorder enum to a Brush for BorderBrush property.
    /// </summary>
    public class CanvasBorderToBrushConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is CanvasElementBorder border)
            {
                return border switch
                {
                    CanvasElementBorder.None => Brushes.Transparent,
                    CanvasElementBorder.Solid => Brushes.Black,
                    _ => Brushes.Transparent
                };
            }
            return Brushes.Transparent;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
