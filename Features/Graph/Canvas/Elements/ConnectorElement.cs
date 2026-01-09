using CommunityToolkit.Mvvm.ComponentModel;

namespace Embarch.Features.Graph.Canvas.Elements
{
    /// <summary>
    /// Represents a visual connection (arrow) between two canvas elements.
    /// </summary>
    public sealed partial class ConnectorElement : CanvasElementModel
    {
        /// <summary>
        /// The source element this connector originates from.
        /// </summary>
        [ObservableProperty]
        private CanvasElementModel? _source;

        /// <summary>
        /// The target element this connector points to.
        /// </summary>
        [ObservableProperty]
        private CanvasElementModel? _target;

        /// <summary>
        /// Starting X coordinate of the connector line.
        /// </summary>
        [ObservableProperty]
        private double _x1;

        /// <summary>
        /// Starting Y coordinate of the connector line.
        /// </summary>
        [ObservableProperty]
        private double _y1;

        /// <summary>
        /// Ending X coordinate of the connector line.
        /// </summary>
        [ObservableProperty]
        private double _x2;

        /// <summary>
        /// Ending Y coordinate of the connector line.
        /// </summary>
        [ObservableProperty]
        private double _y2;

        /// <summary>
        /// Stroke thickness for the connector line.
        /// </summary>
        [ObservableProperty]
        private double _strokeThickness = 1.5;

        public ConnectorElement()
        {
            // Connectors don't have traditional width/height/position
            Width = 0;
            Height = 0;
        }

        public ConnectorElement(CanvasElementModel source, CanvasElementModel target) : this()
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
        /// Updates the line endpoints based on source and target positions.
        /// Connects from the bottom center of source to the top center of target.
        /// </summary>
        public void UpdateEndpoints()
        {
            if (Source == null || Target == null)
                return;

            // Start from bottom center of source
            X1 = Source.X + (Source.Width / 2);
            Y1 = Source.Y + Source.Height;

            // End at top center of target
            X2 = Target.X + (Target.Width / 2);
            Y2 = Target.Y;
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
    }
}
