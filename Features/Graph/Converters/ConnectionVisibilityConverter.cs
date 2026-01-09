using Embarch.Features.Graph.Canvas.Elements;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace Embarch.Features.Graph.Converters
{
    /// <summary>
    /// Multi-value converter that determines visibility based on element type and show flags.
    /// Used to control visibility of ConnectionBeam and ConnectorElement/FunctionConnector elements.
    /// </summary>
    public class ConnectionVisibilityConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values.Length < 3 || values[0] == DependencyProperty.UnsetValue)
                return Visibility.Visible;

            var element = values[0];
            var showBeams = values[1] is bool beams && beams;
            var showArrows = values[2] is bool arrows && arrows;

            // ConnectionBeam visibility
            if (element is ConnectionBeam)
            {
                return showBeams ? Visibility.Visible : Visibility.Collapsed;
            }

            // ConnectorElement and FunctionConnector visibility (both are arrow types)
            if (element is ConnectorElement || element is FunctionConnector)
            {
                return showArrows ? Visibility.Visible : Visibility.Collapsed;
            }

            // All other elements are always visible
            return Visibility.Visible;
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
