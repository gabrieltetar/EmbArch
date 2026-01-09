using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;
using System.Windows;
using WpfCanvas = System.Windows.Controls.Canvas;

namespace Embarch.Features.Graph.Canvas
{
    /// <summary>
    /// Message sent when selection changes in the canvas.
    /// </summary>
    public class SelectionChangedMessage
    {
        public ISelectable? SelectedItem { get; init; }
        public ISelectable? PreviousItem { get; init; }
    }

    /// <summary>
    /// Selection manager service for managing element selection and z-index.
    /// Registered as a singleton in DI container for application-wide selection state.
    /// Uses WeakReferenceMessenger to broadcast selection changes.
    /// </summary>
    public partial class SelectionManager : ObservableObject
    {
        private readonly IMessenger _messenger;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasSelection))]
        private ISelectable? _selected;

        private long _zCounter = 0; // monotonic counter used to bring elements to front

        public bool HasSelection => Selected != null;

        public SelectionManager() : this(WeakReferenceMessenger.Default)
        {
        }

        public SelectionManager(IMessenger messenger)
        {
            _messenger = messenger ?? throw new ArgumentNullException(nameof(messenger));
        }

        partial void OnSelectedChanged(ISelectable? oldValue, ISelectable? newValue)
        {
            // Broadcast selection change via messenger
            _messenger.Send(new SelectionChangedMessage
            {
                SelectedItem = newValue,
                PreviousItem = oldValue
            });
        }

        /// <summary>
        /// Selects the provided item. If additive is false, the previous selection is cleared.
        /// </summary>
        public void Select(ISelectable? item, bool additive = false)
        {
            if (!additive)
            {
                if (Selected != null && !ReferenceEquals(Selected, item))
                    Selected.IsSelected = false;
            }

            if (item != null)
            {
                item.IsSelected = true;
                Selected = item;
            }
            else
            {
                Selected = null;
            }
        }

        /// <summary>
        /// Convenience: deselect everything.
        /// </summary>
        public void ClearSelection()
        {
            Select(null);
        }

        /// <summary>
        /// Bring a UI element (typically the content presenter / template root) to front in its parent Canvas
        /// by increasing the global z-index counter and applying it to the element.
        /// </summary>
        public void BringToFront(FrameworkElement? fe)
        {
            if (fe == null) return;

            // find parent Canvas (walk up)
            DependencyObject? cur = fe;
            while (cur != null && !(cur is WpfCanvas))
                cur = LogicalTreeHelper.GetParent(cur);

            if (cur is WpfCanvas)
            {
                WpfCanvas.SetZIndex(fe, (int)(++_zCounter % int.MaxValue));
            }
        }
    }
}