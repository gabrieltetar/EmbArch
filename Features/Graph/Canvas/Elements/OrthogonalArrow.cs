using System.Windows;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Embarch.Features.Graph.Canvas.Elements
{
    /// <summary>
    /// A custom shape that renders an orthogonal (rectangular) path with an arrowhead at the end.
    /// Routes from the right edge of source to left edge of target with rectangular segments.
    /// </summary>
    public class OrthogonalArrow : Shape
    {
        public static readonly DependencyProperty SourceXProperty =
            DependencyProperty.Register(nameof(SourceX), typeof(double), typeof(OrthogonalArrow),
                new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.AffectsMeasure));

        public static readonly DependencyProperty SourceYProperty =
            DependencyProperty.Register(nameof(SourceY), typeof(double), typeof(OrthogonalArrow),
                new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.AffectsMeasure));

        public static readonly DependencyProperty TargetXProperty =
            DependencyProperty.Register(nameof(TargetX), typeof(double), typeof(OrthogonalArrow),
                new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.AffectsMeasure));

        public static readonly DependencyProperty TargetYProperty =
            DependencyProperty.Register(nameof(TargetY), typeof(double), typeof(OrthogonalArrow),
                new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.AffectsMeasure));

        public static readonly DependencyProperty SourceRightEdgeProperty =
            DependencyProperty.Register(nameof(SourceRightEdge), typeof(double), typeof(OrthogonalArrow),
                new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.AffectsMeasure));

        public static readonly DependencyProperty TargetLeftEdgeProperty =
            DependencyProperty.Register(nameof(TargetLeftEdge), typeof(double), typeof(OrthogonalArrow),
                new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.AffectsMeasure));

        public static readonly DependencyProperty MarginProperty =
            DependencyProperty.Register(nameof(Margin), typeof(double), typeof(OrthogonalArrow),
                new FrameworkPropertyMetadata(15.0, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty ArrowLengthProperty =
            DependencyProperty.Register(nameof(ArrowLength), typeof(double), typeof(OrthogonalArrow),
                new FrameworkPropertyMetadata(10.0, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty ArrowAngleProperty =
            DependencyProperty.Register(nameof(ArrowAngle), typeof(double), typeof(OrthogonalArrow),
                new FrameworkPropertyMetadata(30.0, FrameworkPropertyMetadataOptions.AffectsRender));

        public double SourceX
        {
            get => (double)GetValue(SourceXProperty);
            set => SetValue(SourceXProperty, value);
        }

        public double SourceY
        {
            get => (double)GetValue(SourceYProperty);
            set => SetValue(SourceYProperty, value);
        }

        public double TargetX
        {
            get => (double)GetValue(TargetXProperty);
            set => SetValue(TargetXProperty, value);
        }

        public double TargetY
        {
            get => (double)GetValue(TargetYProperty);
            set => SetValue(TargetYProperty, value);
        }

        public double SourceRightEdge
        {
            get => (double)GetValue(SourceRightEdgeProperty);
            set => SetValue(SourceRightEdgeProperty, value);
        }

        public double TargetLeftEdge
        {
            get => (double)GetValue(TargetLeftEdgeProperty);
            set => SetValue(TargetLeftEdgeProperty, value);
        }

        public double Margin
        {
            get => (double)GetValue(MarginProperty);
            set => SetValue(MarginProperty, value);
        }

        public double ArrowLength
        {
            get => (double)GetValue(ArrowLengthProperty);
            set => SetValue(ArrowLengthProperty, value);
        }

        public double ArrowAngle
        {
            get => (double)GetValue(ArrowAngleProperty);
            set => SetValue(ArrowAngleProperty, value);
        }

        protected override Geometry DefiningGeometry
        {
            get
            {
                var geometryGroup = new GeometryGroup();

                var firstSegmentEndX = SourceRightEdge + Margin;
                var midY = (SourceY + TargetY) / 2.0;
                var lastSegmentStartX = TargetLeftEdge - Margin;

                var pathFigure = new PathFigure { StartPoint = new Point(SourceX, SourceY), IsFilled = false };

                pathFigure.Segments.Add(new LineSegment(new Point(firstSegmentEndX, SourceY), true));
                pathFigure.Segments.Add(new LineSegment(new Point(firstSegmentEndX, midY), true));
                pathFigure.Segments.Add(new LineSegment(new Point(lastSegmentStartX, midY), true));
                pathFigure.Segments.Add(new LineSegment(new Point(lastSegmentStartX, TargetY), true));
                pathFigure.Segments.Add(new LineSegment(new Point(TargetX, TargetY), true));

                var pathGeometry = new PathGeometry();
                pathGeometry.Figures.Add(pathFigure);
                geometryGroup.Children.Add(pathGeometry);

                var arrowAngleRad = ArrowAngle * Math.PI / 180.0;

                double topX = TargetX - ArrowLength * Math.Cos(arrowAngleRad);
                double topY = TargetY - ArrowLength * Math.Sin(arrowAngleRad);

                double bottomX = TargetX - ArrowLength * Math.Cos(-arrowAngleRad);
                double bottomY = TargetY - ArrowLength * Math.Sin(-arrowAngleRad);

                var arrowFigure = new PathFigure { StartPoint = new Point(TargetX, TargetY), IsClosed = true, IsFilled = true };
                arrowFigure.Segments.Add(new LineSegment(new Point(topX, topY), true));
                arrowFigure.Segments.Add(new LineSegment(new Point(bottomX, bottomY), true));

                var arrowGeometry = new PathGeometry();
                arrowGeometry.Figures.Add(arrowFigure);
                geometryGroup.Children.Add(arrowGeometry);

                return geometryGroup;
            }
        }
    }
}
