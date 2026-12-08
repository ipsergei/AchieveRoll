using System.Windows;

namespace AchieveRoll.Wpf
{
    public partial class ClearHistoryWindow : Window
    {
        public ClearHistoryWindow()
        {
            InitializeComponent();
        }

        private void ConfirmButton_Click(
            object sender, RoutedEventArgs e)
        {
            DialogResult = true;
        }
    }
}