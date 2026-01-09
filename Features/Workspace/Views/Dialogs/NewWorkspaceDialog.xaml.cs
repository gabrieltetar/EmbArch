using System.Windows;

namespace Embarch.Features.Workspace.Views.Dialogs
{
    public partial class NewWorkspaceDialog : Window
    {
        public bool CreateNewWorkspace { get; private set; } = false;

        public NewWorkspaceDialog()
        {
            InitializeComponent();
        }

        private void Yes_Click(object sender, RoutedEventArgs e)
        {
            CreateNewWorkspace = true;
            DialogResult = true;
            Close();
        }

        private void No_Click(object sender, RoutedEventArgs e)
        {
            CreateNewWorkspace = false;
            DialogResult = false;
            Close();
        }
    }
}