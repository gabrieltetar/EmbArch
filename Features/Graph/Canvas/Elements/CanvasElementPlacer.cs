using Embarch.Core.Analysis;

namespace Embarch.Features.Graph.Canvas.Elements
{
    static internal class CanvasElementPlacer
    {
        // Z-order constants
        private const int BeamZOrder = -10;         // Beams in the far back (background layer)
        private const int ConnectorZOrder = 0;      // Connectors at the back (for future highlighting)
        private const int UmlElementZOrder = 100;   // UML elements on top

        static public void DefaultUmlPlacement(List<UmlClassElement> elements)
        {
            if (elements == null || elements.Count == 0)
                return;

            const double horizontalSpacing = 80.0;
            const double verticalSpacing = 150.0; // Increased for arrow visibility
            const double startX = 100.0;
            const double startY = 80.0;

            // Group elements by their Family type (this creates the tree hierarchy)
            var familyGroups = new List<(EmbFamily Family, List<UmlClassElement> Elements)>
            {
                (EmbFamily.Application, elements.Where(e => e.GetFamilyType() == EmbFamily.Application).ToList()),
                (EmbFamily.Middlewares, elements.Where(e => e.GetFamilyType() == EmbFamily.Middlewares).ToList()),
                (EmbFamily.Drivers, elements.Where(e => e.GetFamilyType() == EmbFamily.Drivers).ToList()),
                (EmbFamily.Other, elements.Where(e => e.GetFamilyType() == EmbFamily.Other).ToList())
            };

            double currentY = startY;

            foreach (var (family, familyElements) in familyGroups)
            {
                if (familyElements.Count == 0)
                    continue;

                // Center elements within each family layer
                double totalWidth = familyElements.Sum(e => e.Width) + (familyElements.Count - 1) * horizontalSpacing;
                double layerStartX = startX + (Math.Max(0, 800 - totalWidth) / 2); // Center in 800px wide space

                PlaceElementsInRow(familyElements, layerStartX, currentY, horizontalSpacing);

                double maxHeight = familyElements.Max(e => e.Height);
                currentY += maxHeight + verticalSpacing;
            }
        }

        private static void PlaceElementsInRow(List<UmlClassElement> elements, double startX, double y, double spacing)
        {
            double currentX = startX;

            foreach (var element in elements)
            {
                element.X = currentX;
                element.Y = y;
                element.Z = UmlElementZOrder; // Set Z-order to place on top
                currentX += element.Width + spacing;
            }
        }

        /// <summary>
        /// Sets the Z-order for a connector element to appear behind UML elements.
        /// </summary>
        public static void SetConnectorZOrder(ConnectorElement connector)
        {
            if (connector != null)
            {
                connector.Z = ConnectorZOrder;
            }
        }

        /// <summary>
        /// Sets the Z-order for a connection beam to appear in the far background.
        /// </summary>
        public static void SetBeamZOrder(ConnectionBeam beam)
        {
            if (beam != null)
            {
                beam.Z = BeamZOrder;
            }
        }
    }
}
