using CommunityToolkit.Mvvm.ComponentModel;

namespace Embarch.Features.Graph.Canvas.Elements
{
    public sealed partial class FunctionConnector : CanvasElementModel
    {
        [ObservableProperty]
        private FunctionElement? _source;

        [ObservableProperty]
        private FunctionElement? _target;

        [ObservableProperty]
        private double _sourceX;

        [ObservableProperty]
        private double _sourceY;

        [ObservableProperty]
        private double _targetX;

        [ObservableProperty]
        private double _targetY;

        [ObservableProperty]
        private double _sourceRightEdge;

        [ObservableProperty]
        private double _targetLeftEdge;

        [ObservableProperty]
        private double _strokeThickness = 2.0;

        // Keep old properties for backward compatibility
        public double X1
        {
            get => SourceX;
            set => SourceX = value;
        }

        public double Y1
        {
            get => SourceY;
            set => SourceY = value;
        }

        public double X2
        {
            get => TargetX;
            set => TargetX = value;
        }

        public double Y2
        {
            get => TargetY;
            set => TargetY = value;
        }

        public FunctionConnector()
        {
            Width = 0;
            Height = 0;
        }

        public FunctionConnector(FunctionElement source, FunctionElement target) : this()
        {
            Source = source;
            Target = target;

            SubscribeToUpdates();
            UpdateEndpoints();
        }

        private void SubscribeToUpdates()
        {
            if (Source != null)
            {
                Source.PropertyChanged += OnFunctionPropertyChanged;
            }
            if (Target != null)
            {
                Target.PropertyChanged += OnFunctionPropertyChanged;
            }
        }

        private void UnsubscribeFromUpdates()
        {
            if (Source != null)
            {
                Source.PropertyChanged -= OnFunctionPropertyChanged;
            }
            if (Target != null)
            {
                Target.PropertyChanged -= OnFunctionPropertyChanged;
            }
        }

        private void OnFunctionPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(FunctionElement.RightAnchorX) ||
                e.PropertyName == nameof(FunctionElement.RightAnchorY) ||
                e.PropertyName == nameof(FunctionElement.LeftAnchorX) ||
                e.PropertyName == nameof(FunctionElement.LeftAnchorY))
            {
                UpdateEndpoints();
            }
        }

        public void UpdateEndpoints()
        {
            if (Source == null || Target == null)
                return;

            var sourceParent = Source.GetParentClass();
            var targetParent = Target.GetParentClass();

            if (sourceParent == null || targetParent == null)
                return;

            var newSourceX = Source.RightAnchorX;
            var newSourceY = Source.RightAnchorY;

            var newTargetX = Target.LeftAnchorX;
            var newTargetY = Target.LeftAnchorY;

            var newSourceRightEdge = sourceParent.X + sourceParent.Width;
            var newTargetLeftEdge = targetParent.X;

            if (Math.Abs(SourceX - newSourceX) > 0.1 || Math.Abs(SourceY - newSourceY) > 0.1 ||
                Math.Abs(TargetX - newTargetX) > 0.1 || Math.Abs(TargetY - newTargetY) > 0.1 ||
                Math.Abs(SourceRightEdge - newSourceRightEdge) > 0.1 ||
                Math.Abs(TargetLeftEdge - newTargetLeftEdge) > 0.1)
            {
                SourceX = newSourceX;
                SourceY = newSourceY;
                TargetX = newTargetX;
                TargetY = newTargetY;
                SourceRightEdge = newSourceRightEdge;
                TargetLeftEdge = newTargetLeftEdge;
            }
        }

        partial void OnSourceChanged(FunctionElement? oldValue, FunctionElement? newValue)
        {
            UnsubscribeFromUpdates();
            SubscribeToUpdates();
            UpdateEndpoints();
        }

        partial void OnTargetChanged(FunctionElement? oldValue, FunctionElement? newValue)
        {
            UnsubscribeFromUpdates();
            SubscribeToUpdates();
            UpdateEndpoints();
        }
    }
}
