using System.Windows;

namespace fl
{
    public partial class EditWordWindow : Window
    {
        public string Polish => TxtPolish.Text.Trim();
        public string English => TxtEnglish.Text.Trim();
        public string Difficulty => (ComboDifficulty.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content?.ToString() ?? "Medium";

        public EditWordWindow(string polish = "", string english = "", string difficulty = "Medium")
        {
            InitializeComponent();
            TxtPolish.Text = polish;
            TxtEnglish.Text = english;
            foreach (var item in ComboDifficulty.Items)
            {
                if ((item as System.Windows.Controls.ComboBoxItem)?.Content?.ToString() == difficulty)
                {
                    ComboDifficulty.SelectedItem = item;
                    break;
                }
            }
            if (ComboDifficulty.SelectedIndex < 0) ComboDifficulty.SelectedIndex = 1;
        }

        private void Ok_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(Polish) || string.IsNullOrWhiteSpace(English))
            {
                MessageBox.Show("Wype³nij oba pola.", "Walidacja", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            DialogResult = true;
            Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}