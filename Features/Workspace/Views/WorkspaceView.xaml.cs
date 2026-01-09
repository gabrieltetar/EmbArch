using Embarch.Core.Analysis;
using Embarch.Core.Models;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

namespace Embarch.Features.Workspace.Views
{
    /// <summary>
    /// Interaction logic for WorkspaceView.xaml
    /// </summary>
    public partial class WorkspaceView : UserControl
    {
        public WorkspaceView()
        {
            InitializeComponent();
        }
    }

    /// <summary>
    /// Style selector that applies different styles to EmbFolder and EmbFile items in the TreeView.
    /// This prevents binding errors when trying to bind IsExpanded to EmbFile objects.
    /// </summary>
    public class FileSystemItemStyleSelector : StyleSelector
    {
        public Style? FolderStyle { get; set; }
        public Style? FileStyle { get; set; }

        public override Style? SelectStyle(object item, DependencyObject container)
        {
            return item switch
            {
                EmbFolder => FolderStyle,
                EmbFile => FileStyle,
                _ => base.SelectStyle(item, container)
            };
        }
    }

    /// <summary>
    /// Converts EmbFamily enum to a single-letter badge string.
    /// Returns empty string for "Other" family type (no badge shown).
    /// </summary>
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
                    EmbFamily.Other => "",
                    _ => ""
                };
            }
            return "";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    /// <summary>
    /// Converts EmbFamily enum to a color for the badge background.
    /// </summary>
    public class FolderFamilyToBadgeColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is EmbFamily family)
            {
                return family switch
                {
                    EmbFamily.Application => new SolidColorBrush(Color.FromRgb(0, 120, 215)),    // Blue
                    EmbFamily.Middlewares => new SolidColorBrush(Color.FromRgb(16, 124, 16)),    // Green
                    EmbFamily.Drivers => new SolidColorBrush(Color.FromRgb(232, 17, 35)),        // Red
                    EmbFamily.Other => Brushes.Transparent,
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