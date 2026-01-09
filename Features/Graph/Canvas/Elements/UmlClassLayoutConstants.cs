namespace Embarch.Features.Graph.Canvas.Elements
{
    public static class UmlClassLayoutConstants
    {
        public const double ClassBorderPadding = 12.0;
        public const double ClassBorderCornerRadius = 2.0;

        public const double TitleBottomMargin = 8.0;

        public const double FunctionBorderHorizontalPadding = 2.0;
        public const double FunctionBorderVerticalPadding = 1.0;
        public const double FunctionBorderCornerRadius = 2.0;

        public const double FunctionTextVerticalMargin = 3.0;

        public const double MinClassWidth = 120.0;
        public const double MinClassHeight = 100.0;  // Increased to ensure adequate space for 1-2 methods
        public const double ClassWidthBuffer = 20.0;
        public const double ClassHeightBuffer = 15.0;  // Increased buffer to account for rounding and border thickness

        public const double TitleTextSpacing = 8.0;
        public const double FunctionSpacing = 6.0;
    }
}
