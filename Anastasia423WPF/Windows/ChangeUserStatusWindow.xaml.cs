using System;
using System.Windows;
using System.Windows.Controls;

namespace Anastasia423WPF.Windows
{
    public partial class ChangeUserStatusWindow : Window
    {
        private User _selectedUser;

        public ChangeUserStatusWindow(User user)
        {
            InitializeComponent();
            _selectedUser = user;

            foreach (ComboBoxItem item in StatusCombo.Items)
            {
                if (string.Equals(item.Content.ToString(), _selectedUser.Status, StringComparison.OrdinalIgnoreCase))
                {
                    StatusCombo.SelectedItem = item;
                    break;
                }
            }

            if (StatusCombo.SelectedItem == null)
            {
                StatusCombo.SelectedIndex = 0;
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            var selected = StatusCombo.SelectedItem as ComboBoxItem;
            if (selected == null)
            {
                MessageBox.Show("Выберите статус!");
                return;
            }

            _selectedUser.Status = selected.Content.ToString();

            try
            {
                Core.Context.SaveChanges();
                this.DialogResult = true;
            }
            catch (Exception ex)
            {
                Core.Context.Entry(_selectedUser).Reload();
                MessageBox.Show("Ошибка при сохранении: " + ex.Message);
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e) => this.DialogResult = false;
    }
}
