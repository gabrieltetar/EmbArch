using CommunityToolkit.Mvvm.ComponentModel;

namespace Embarch.Features.Graph.Canvas.Elements
{
    public enum CanvasElementBorder
    {
        None,
        Solid
    }

    public abstract partial class CanvasElementModel : ObservableObject, ICanvasPosition, ISelectable
    {
        [ObservableProperty]
        private double _x;

        [ObservableProperty]
        private double _y;

        [ObservableProperty]
        private int _z;

        [ObservableProperty]
        private double _width;

        [ObservableProperty]
        private double _height;

        [ObservableProperty]
        private CanvasElementBorder _border;

        [ObservableProperty]
        private string _title = string.Empty;

        [ObservableProperty]
        private string _text = string.Empty;

        // Shared font-size values that can be bound from XAML
        [ObservableProperty]
        private double _titleFontSize = 14.0;

        [ObservableProperty]
        private double _textFontSize = 12.0;

        [ObservableProperty]
        private bool _isSelected;
    }
}
