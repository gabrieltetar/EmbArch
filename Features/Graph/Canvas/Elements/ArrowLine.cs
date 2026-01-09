using System.Windows;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Embarch.Features.Graph.Canvas.Elements
{
    /// <summary>
    /// A custom shape that renders a line with an arrowhead at the end.
    /// </summary>
    public class ArrowLine : Shape
    {
        // Dependency properties for the start and end points
        public static readonly DependencyProperty X1Property =
            DependencyProperty.Register(nameof(X1), typeof(double), typeof(ArrowLine),
                new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.AffectsMeasure));

        public static readonly DependencyProperty Y1Property =
            DependencyProperty.Register(nameof(Y1), typeof(double), typeof(ArrowLine),
                new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.AffectsMeasure));

        public static readonly DependencyProperty X2Property =
            DependencyProperty.Register(nameof(X2), typeof(double), typeof(ArrowLine),
                new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.AffectsMeasure));

        public static readonly DependencyProperty Y2Property =
            DependencyProperty.Register(nameof(Y2), typeof(double), typeof(ArrowLine),
                new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.AffectsMeasure));

        public static readonly DependencyProperty ArrowLengthProperty =
            DependencyProperty.Register(nameof(ArrowLength), typeof(double), typeof(ArrowLine),
                new FrameworkPropertyMetadata(10.0, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty ArrowAngleProperty =
            DependencyProperty.Register(nameof(ArrowAngle), typeof(double), typeof(ArrowLine),
                new FrameworkPropertyMetadata(30.0, FrameworkPropertyMetadataOptions.AffectsRender));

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
                var geometry = new GeometryGroup();

                // Main line
                var line = new LineGeometry(new Point(X1, Y1), new Point(X2, Y2));
                geometry.Children.Add(line);

                // Calculate arrowhead
                double angle = Math.Atan2(Y2 - Y1, X2 - X1);
                double arrowAngleRad = ArrowAngle * Math.PI / 180.0;

                // Left side of arrowhead
                double leftX = X2 - ArrowLength * Math.Cos(angle - arrowAngleRad);
                double leftY = Y2 - ArrowLength * Math.Sin(angle - arrowAngleRad);

                // Right side of arrowhead
                double rightX = X2 - ArrowLength * Math.Cos(angle + arrowAngleRad);
                double rightY = Y2 - ArrowLength * Math.Sin(angle + arrowAngleRad);

                // Create arrowhead triangle
                var arrowHead = new PathGeometry();
                var figure = new PathFigure { StartPoint = new Point(X2, Y2) };
                figure.Segments.Add(new LineSegment(new Point(leftX, leftY), true));
                figure.Segments.Add(new LineSegment(new Point(rightX, rightY), true));
                figure.IsClosed = true;
                figure.IsFilled = true;
                arrowHead.Figures.Add(figure);

                geometry.Children.Add(arrowHead);

                return geometry;
            }
        }
    }
}
