using Embarch.Features.Workspace.ViewModels;
using System.Windows;

namespace Embarch.Features.Workspace.Views.ExternalFolderSelection
{
    /// <summary>
    /// Interaction logic for ExternalFolderSelectionView.xaml
    /// </summary>
    public partial class ExternalFolderSelectionView : Window
    {
        public bool ChangesApplied { get; private set; }

        public ExternalFolderSelectionView()
        {
            InitializeComponent();

            // Ensure ViewModel is disposed when window closes
            Closed += (s, e) =>
            {
                if (DataContext is IDisposable disposable)
                {
                    disposable.Dispose();
                }
            };
        }

        private void OK_Click(object sender, RoutedEventArgs e)
        {
            // Apply changes through the ViewModel
            if (DataContext is ExternalFolderSelectionViewModel viewModel)
            {
                viewModel.ApplyChanges();
                ChangesApplied = true;
            }

            DialogResult = true;
            Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            ChangesApplied = false;
            DialogResult = false;
            Close();
        }
    }
}
