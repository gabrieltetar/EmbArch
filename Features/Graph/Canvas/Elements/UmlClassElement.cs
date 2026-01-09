using Embarch.Core.Analysis;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace Embarch.Features.Graph.Canvas.Elements
{
    /// <summary>
    /// Represents a UML class box on the canvas, containing the entity name (title) and a list of functions.
    /// Automatically calculates its size based on text content to prevent truncation.
    /// </summary>
    public class UmlClassElement : CanvasElementModel
    {
        private readonly EmbEntity backendEntity;

        public ObservableCollection<FunctionElement> Functions { get; } = new();

        public UmlClassElement(EmbEntity embEntity)
        {
            backendEntity = embEntity;
            PopulateTitleAndFunctions();
            UpdateSizeFromTitleAndFunctions();
            Border = CanvasElementBorder.Solid;
        }

        /// <summary>
        /// Populates the title from the entity name and creates FunctionElement instances for each method.
        /// Each function element is linked back to this parent class.
        /// </summary>
        private void PopulateTitleAndFunctions()
        {
            if (backendEntity is null)
            {
                Title = string.Empty;
                Functions.Clear();
                return;
            }

            Title = backendEntity.Name ?? string.Empty;

            var methods = backendEntity.Methods;
            if (methods == null || methods.Count == 0)
            {
                Functions.Clear();
                return;
            }

            Functions.Clear();
            foreach (var method in methods)
            {
                var functionElement = new FunctionElement(method, TextFontSize);
                functionElement.SetParentClass(this);
                Functions.Add(functionElement);
            }
        }

        /// <summary>
        /// Calculates and updates the Width and Height of the UML class box based on the title and function text content.
        /// Uses FormattedText to accurately measure text dimensions, preventing truncation.
        /// Adds generous padding and buffer space to ensure all text displays properly.
        /// </summary>
        private void UpdateSizeFromTitleAndFunctions()
        {
            double titleFontSize = TitleFontSize;
            double textFontSize = TextFontSize;

            // Get DPI scaling factor for accurate text measurement
            double pixelsPerDip = 1.0;
            try
            {
                if (Application.Current?.MainWindow != null)
                {
                    pixelsPerDip = VisualTreeHelper.GetDpi(Application.Current.MainWindow).PixelsPerDip;
                }
            }
            catch
            {
                pixelsPerDip = 1.0;
            }

            // Measure title text
            double titleWidth = 0.0;
            double titleHeight = 0.0;
            if (!string.IsNullOrEmpty(Title))
            {
                var titleTypeface = new Typeface(SystemFonts.MessageFontFamily, FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
                var ft = new FormattedText(
                    Title,
                    CultureInfo.CurrentCulture,
                    FlowDirection.LeftToRight,
                    titleTypeface,
                    titleFontSize,
                    Brushes.Black,
                    pixelsPerDip);

                titleWidth = Math.Ceiling(ft.Width);
                titleHeight = Math.Ceiling(ft.Height);
            }

            // Measure function text - account for ALL XAML layout elements
            double functionsWidth = 0.0;
            double functionsHeight = 0.0;
            if (Functions.Count > 0)
            {
                var textTypeface = new Typeface(SystemFonts.MessageFontFamily, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);

                foreach (var function in Functions)
                {
                    var measureText = string.IsNullOrEmpty(function.DisplayName) ? " " : function.DisplayName;
                    var ftLine = new FormattedText(
                        measureText,
                        CultureInfo.CurrentCulture,
                        FlowDirection.LeftToRight,
                        textTypeface,
                        textFontSize,
                        Brushes.Black,
                        pixelsPerDip);

                    // Width: text width + horizontal padding from Border (2px on each side)
                    double functionWidth = Math.Ceiling(ftLine.Width) + (UmlClassLayoutConstants.FunctionBorderHorizontalPadding * 2);
                    functionsWidth = Math.Max(functionsWidth, functionWidth);

                    // Height calculation for each function item:
                    // - Base text height
                    // - TextBlock Margin="0,3" adds 3px top + 3px bottom = 6px
                    // - Border Padding="2,1" adds 1px top + 1px bottom = 2px
                    double textHeight = Math.Ceiling(ftLine.Height);
                    double marginHeight = UmlClassLayoutConstants.FunctionTextVerticalMargin * 2; // 6px
                    double paddingHeight = UmlClassLayoutConstants.FunctionBorderVerticalPadding * 2; // 2px
                    double borderHeight = 1.0 * 2; // BorderThickness="1" on Border = 2px total

                    double functionItemHeight = textHeight + marginHeight + paddingHeight + borderHeight;
                    functionsHeight += functionItemHeight;
                }
            }

            // Calculate final dimensions
            double contentWidth = Math.Max(titleWidth, functionsWidth);
            double contentHeight = titleHeight;

            // Add title bottom margin (Margin="0,0,0,8" on title TextBlock)
            if (Functions.Count > 0)
            {
                contentHeight += UmlClassLayoutConstants.TitleBottomMargin + functionsHeight;
            }

            // Final dimensions:
            // Width: content + border padding (12px each side) + width buffer
            Width = Math.Max(
                UmlClassLayoutConstants.MinClassWidth,
                contentWidth + (UmlClassLayoutConstants.ClassBorderPadding * 2) + UmlClassLayoutConstants.ClassWidthBuffer
            );

            // Height: content + border padding (12px top + bottom) + height buffer
            Height = Math.Max(
                UmlClassLayoutConstants.MinClassHeight,
                contentHeight + (UmlClassLayoutConstants.ClassBorderPadding * 2) + UmlClassLayoutConstants.ClassHeightBuffer
            );
        }

        /// <summary>
        /// Gets the family type (Application, Middlewares, Drivers) of the underlying entity.
        /// Used for visual styling and grouping in the graph.
        /// </summary>
        public EmbFamily GetFamilyType() => backendEntity.Family;
    }
}
