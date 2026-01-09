namespace Embarch.Features.Graph.Canvas
{
    /// <summary>
    /// Marker interface for models that can be selected in the UI.
    /// </summary>
    public interface ISelectable
    {
        bool IsSelected { get; set; }
    }
}