using System.Windows;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Embarch.Features.Graph.Canvas.Elements
{
    /// <summary>
    /// A custom shape that renders a wide beam (rectangle) between two points.
    /// Creates a visual "connection band" between entities.
    /// </summary>
    public class BeamShape : Shape
    {
        // Dependency properties for the start and end points
        public static readonly DependencyProperty X1Property =
            DependencyProperty.Register(nameof(X1), typeof(double), typeof(BeamShape),
                new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.AffectsMeasure));

        public static readonly DependencyProperty Y1Property =
            DependencyProperty.Register(nameof(Y1), typeof(double), typeof(BeamShape),
                new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.AffectsMeasure));

        public static readonly DependencyProperty X2Property =
            DependencyProperty.Register(nameof(X2), typeof(double), typeof(BeamShape),
                new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.AffectsMeasure));

        public static readonly DependencyProperty Y2Property =
            DependencyProperty.Register(nameof(Y2), typeof(double), typeof(BeamShape),
                new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.AffectsMeasure));

        public static readonly DependencyProperty BeamWidthProperty =
            DependencyProperty.Register(nameof(BeamWidth), typeof(double), typeof(BeamShape),
                new FrameworkPropertyMetadata(40.0, FrameworkPropertyMetadataOptions.AffectsRender));

        public double X1
        {
            get => (double)GetValue(X1Property);
            set => SetValue(X1Property, value);
        }

        public double Y1
        {
            get => (double)GetValue(Y1Property);
            set => SetValue(Y1Property, value);
        }

        public double X2
        {
            get => (double)GetValue(X2Property);
            set => SetValue(X2Property, value);
        }

        public double Y2
        {
            get => (double)GetValue(Y2Property);
            set => SetValue(Y2Property, value);
        }

        public double BeamWidth
        {
            get => (double)GetValue(BeamWidthProperty);
            set => SetValue(BeamWidthProperty, value);
        }

        protected override Geometry DefiningGeometry
        {
            get
            {
                // Calculate the angle and perpendicular offset for the beam
                double dx = X2 - X1;
                double dy = Y2 - Y1;
                double length = Math.Sqrt(dx * dx + dy * dy);

                if (length < 0.001)
                {
                    // If points are too close, return empty geometry
                    return Geometry.Empty;
                }

                // Normalize direction vector
                double dirX = dx / length;
                double dirY = dy / length;

                // Perpendicular vector (rotate 90 degrees)
                double perpX = -dirY;
                double perpY = dirX;

                // Calculate the four corners of the beam rectangle
                double halfWidth = BeamWidth / 2.0;

                Point corner1 = new Point(X1 + perpX * halfWidth, Y1 + perpY * halfWidth);
                Point corner2 = new Point(X1 - perpX * halfWidth, Y1 - perpY * halfWidth);
                Point corner3 = new Point(X2 - perpX * halfWidth, Y2 - perpY * halfWidth);
                Point corner4 = new Point(X2 + perpX * halfWidth, Y2 + perpY * halfWidth);

                // Create the beam geometry as a polygon
                var figure = new PathFigure { StartPoint = corner1, IsClosed = true, IsFilled = true };
                figure.Segments.Add(new LineSegment(corner2, true));
                figure.Segments.Add(new LineSegment(corner3, true));
                figure.Segments.Add(new LineSegment(corner4, true));

                var geometry = new PathGeometry();
                geometry.Figures.Add(figure);

                return geometry;
            }
        }
    }
}
