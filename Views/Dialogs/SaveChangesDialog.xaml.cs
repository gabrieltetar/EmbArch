using Embarch.Services;
using System.Windows;

namespace Embarch.Views.Dialogs
{
    public partial class SaveChangesDialog : Window
    {
        public SaveChangesResult Result { get; private set; } = SaveChangesResult.Cancel;

        public SaveChangesDialog(string workspaceName)
        {
            InitializeComponent();
            WorkspaceNameText.Text = $"Workspace: {workspaceName}";
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            Result = SaveChangesResult.Save;
            DialogResult = true;
            Close();
        }

        private void DontSave_Click(object sender, RoutedEventArgs e)
        {
            Result = SaveChangesResult.Discard;
            DialogResult = true;
            Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            Result = SaveChangesResult.Cancel;
            DialogResult = false;
            Close();
        }
    }
}
