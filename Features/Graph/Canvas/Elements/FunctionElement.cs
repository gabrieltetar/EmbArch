using CommunityToolkit.Mvvm.ComponentModel;
using Embarch.Core.Analysis;
using System.ComponentModel;

namespace Embarch.Features.Graph.Canvas.Elements
{
    public partial class FunctionElement : ObservableObject, ISelectable
    {
        private readonly EmbFunction backendFunction;
        private UmlClassElement? _parentClass;

        [ObservableProperty]
        private string _displayName = string.Empty;

        [ObservableProperty]
        private double _fontSize = 12.0;

        [ObservableProperty]
        private bool _isSelected;

        /// <summary>
        /// The Y position of this function element relative to the parent class's Y position.
        /// This is the absolute offset from the parent's Y, including all padding and borders.
        /// </summary>
        [ObservableProperty]
        private double _relativeY;

        /// <summary>
        /// The offset from the top of the parent class (Y position) to the center of this function.
        /// This includes border, padding, title, and the function's position within the list.
        /// Set by FunctionPositionTracker based on actual visual measurements.
        /// </summary>
        [ObservableProperty]
        private double _offsetYFromClassTop;

        [ObservableProperty]
        private double _width;

        [ObservableProperty]
        private double _height = 20.0;

        [ObservableProperty]
        private double _leftAnchorX;

        [ObservableProperty]
        private double _leftAnchorY;

        [ObservableProperty]
        private double _rightAnchorX;

        [ObservableProperty]
        private double _rightAnchorY;

        public FunctionElement(EmbFunction function, double fontSize = 12.0)
        {
            backendFunction = function;
            FontSize = fontSize;
            DisplayName = function?.CoolName ?? string.Empty;
        }

        public void SetParentClass(UmlClassElement parent)
        {
            // Unsubscribe from old parent
            if (_parentClass != null)
            {
                _parentClass.PropertyChanged -= OnParentClassPropertyChanged;
            }

            _parentClass = parent;

            // Subscribe to new parent's position/size changes
            if (_parentClass != null)
            {
                _parentClass.PropertyChanged += OnParentClassPropertyChanged;
            }
        }

        private void OnParentClassPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            // When parent class moves or resizes, update anchor positions
            if (e.PropertyName == nameof(UmlClassElement.X) ||
                e.PropertyName == nameof(UmlClassElement.Width))
            {
                UpdateHorizontalAnchors();
            }
            else if (e.PropertyName == nameof(UmlClassElement.Y))
            {
                UpdateVerticalAnchors();
            }
        }

        /// <summary>
        /// Updates the horizontal anchor positions when parent class X or Width changes.
        /// </summary>
        private void UpdateHorizontalAnchors()
        {
            if (_parentClass == null) return;

            LeftAnchorX = _parentClass.X;
            RightAnchorX = _parentClass.X + _parentClass.Width;
        }

        /// <summary>
        /// Updates the vertical anchor positions when parent class Y changes.
        /// Uses the OffsetYFromClassTop which is calculated by FunctionPositionTracker
        /// from actual visual measurements.
        /// </summary>
        private void UpdateVerticalAnchors()
        {
            if (_parentClass == null) return;

            var centerY = _parentClass.Y + OffsetYFromClassTop;

            LeftAnchorY = centerY;
            RightAnchorY = centerY;
        }

        public UmlClassElement? GetParentClass() => _parentClass;

        public EmbFunction GetBackendFunction() => backendFunction;
    }
}
