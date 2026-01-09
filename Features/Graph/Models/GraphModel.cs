using CommunityToolkit.Mvvm.ComponentModel;
using Embarch.Features.Graph.Canvas.Elements;
using System.Collections.ObjectModel;

namespace Embarch.Features.Graph.Models
{
    /// <summary>
    /// Base class for all graph models. Holds metadata and folder references.
    /// Implements INotifyPropertyChanged for WPF binding.
    /// </summary>
    public partial class GraphModel : ObservableObject
    {
        [ObservableProperty]
        private ItemMetadata _metadata = new ItemMetadata();

        // New: collection of canvas elements owned by this GraphModel.
        public ObservableCollection<CanvasElementModel> CanvasElements { get; } = [];

        internal GraphModel() { }
    }

    /// <summary>
    /// Common metadata used by graphs and analyses.
    /// </summary>
    public sealed partial class ItemMetadata : ObservableObject
    {
        [ObservableProperty]
        private string _name = "";

        [ObservableProperty]
        private string _type = "";

        [ObservableProperty]
        private DateTime _created = DateTime.Now;

        [ObservableProperty]
        private string _description = "";
    }
}