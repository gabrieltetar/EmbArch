using CommunityToolkit.Mvvm.ComponentModel;
using System.Windows.Media;

namespace Embarch.Features.Graph.Canvas.Elements
{
    /// <summary>
    /// Represents a wide background beam connecting two canvas elements.
    /// Provides a visual "connection layer" that shows relationships through colored bands.
    /// </summary>
    public sealed partial class ConnectionBeam : CanvasElementModel
    {
        /// <summary>
        /// The source element this beam originates from.
        /// </summary>
        [ObservableProperty]
        private CanvasElementModel? _source;

        /// <summary>
        /// The target element this beam connects to.
        /// </summary>
        [ObservableProperty]
        private CanvasElementModel? _target;

        /// <summary>
        /// Starting X coordinate of the beam (in logical coordinates).
        /// </summary>
        [ObservableProperty]
        private double _x1;

        /// <summary>
        /// Starting Y coordinate of the beam (in logical coordinates).
        /// </summary>
        [ObservableProperty]
        private double _y1;

        /// <summary>
        /// Ending X coordinate of the beam (in logical coordinates).
        /// </summary>
        [ObservableProperty]
        private double _x2;

        /// <summary>
        /// Ending Y coordinate of the beam (in logical coordinates).
        /// </summary>
        [ObservableProperty]
        private double _y2;

        /// <summary>
        /// Width of the beam (perpendicular to connection line) in logical units.
        /// Default: 40px for wide background effect.
        /// </summary>
        [ObservableProperty]
        private double _beamWidth = 40.0;

        /// <summary>
        /// Opacity of the beam. Default: 0.2 for subtle background effect.
        /// </summary>
        [ObservableProperty]
        private double _beamOpacity = 0.2;

        /// <summary>
        /// Color of the beam. Default: neutral gray.
        /// </summary>
        [ObservableProperty]
        private Brush _beamColor = new SolidColorBrush(Color.FromArgb(255, 158, 158, 158));

        /// <summary>
        /// Whether this beam is currently highlighted (for function selection).
        /// </summary>
        [ObservableProperty]
        private bool _isHighlighted;

        public ConnectionBeam()
        {
            // Beams don't have traditional width/height/position
            Width = 0;
            Height = 0;
        }

        public ConnectionBeam(CanvasElementModel source, CanvasElementModel target) : this()
        {
            Source = source;
            Target = target;

            // Subscribe to position changes
            if (source != null)
            {
                source.PropertyChanged += OnSourceOrTargetPropertyChanged;
            }
            if (target != null)
            {
                target.PropertyChanged += OnSourceOrTargetPropertyChanged;
            }

            UpdateEndpoints();
        }

        private void OnSourceOrTargetPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(X) || e.PropertyName == nameof(Y) ||
                e.PropertyName == nameof(Width) || e.PropertyName == nameof(Height))
            {
                UpdateEndpoints();
            }
        }

        /// <summary>
        /// Updates the beam endpoints based on source and target positions.
        /// Connects from the middle center of source to the middle center of target.
        /// Uses logical coordinates - WPF RenderTransforms will handle zoom/pan.
        /// </summary>
        public void UpdateEndpoints()
        {
            if (Source == null || Target == null)
                return;

            // Calculate logical positions (middle center of source/target)
            // No zoom/pan transformation - let WPF RenderTransform handle it
            X1 = Source.X + (Source.Width / 2);
            Y1 = Source.Y + (Source.Height / 2);
            X2 = Target.X + (Target.Width / 2);
            Y2 = Target.Y + (Target.Height / 2);
        }

        partial void OnSourceChanged(CanvasElementModel? oldValue, CanvasElementModel? newValue)
        {
            if (oldValue != null)
            {
                oldValue.PropertyChanged -= OnSourceOrTargetPropertyChanged;
            }
            if (newValue != null)
            {
                newValue.PropertyChanged += OnSourceOrTargetPropertyChanged;
            }
            UpdateEndpoints();
        }

        partial void OnTargetChanged(CanvasElementModel? oldValue, CanvasElementModel? newValue)
        {
            if (oldValue != null)
            {
                oldValue.PropertyChanged -= OnSourceOrTargetPropertyChanged;
            }
            if (newValue != null)
            {
                newValue.PropertyChanged += OnSourceOrTargetPropertyChanged;
            }
            UpdateEndpoints();
        }

        partial void OnIsHighlightedChanged(bool value)
        {
            // When highlighted, make beam more visible
            BeamOpacity = value ? 0.4 : 0.2;
        }
    }
}
