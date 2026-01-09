using System.Windows;

namespace Embarch.Views.Dialogs
{
    public partial class ProcessChangedContentDialog : Window
    {
        public bool ProcessContent { get; private set; } = false;

        public ProcessChangedContentDialog()
        {
            InitializeComponent();
        }

        private void Yes_Click(object sender, RoutedEventArgs e)
        {
            ProcessContent = true;
            DialogResult = true;
            Close();
        }

        private void No_Click(object sender, RoutedEventArgs e)
        {
            ProcessContent = false;
            DialogResult = false;
            Close();
        }
    }
}