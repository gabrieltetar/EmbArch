using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

namespace Embarch.Shared.Converters
{
    public class TreeViewItemDepthToIndentConverter : IValueConverter
    {
        public double IndentPerLevel { get; set; } = 14.0;

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is TreeViewItem tvi)
            {
                int depth = 0;
                DependencyObject parent = VisualTreeHelper.GetParent(tvi);
                while (parent != null && !(parent is TreeView))
                {
                    if (parent is TreeViewItem)
                        depth++;
                    parent = VisualTreeHelper.GetParent(parent);
                }

                return new Thickness(depth * IndentPerLevel, 0, 0, 0);
            }

            return new Thickness(0);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
