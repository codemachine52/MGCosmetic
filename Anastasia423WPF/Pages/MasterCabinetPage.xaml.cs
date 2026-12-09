using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Anastasia423WPF.Model;

namespace Anastasia423WPF.Pages
{
    public partial class MasterCabinetPage : Page
    {
        private User _master;

        public MasterCabinetPage(User master)
        {
            InitializeComponent();
            _master = master;

            LoadServiceTypes();
            RefreshData();
        }

        private void LoadServiceTypes()
        {
            var types = Core.Context.Apointment
                .Where(a => a.MasterID == _master.ID)
                .Select(a => a.Service)
                .Distinct()
                .ToList();

            ServiceTypeCombo.ItemsSource = types;
        }

        private void RefreshData()
        {
            var query = Core.Context.Apointment
                .Where(a => a.MasterID == _master.ID && a.Status != "Выполнено" && a.Status != "Отменен");

            if (ServiceTypeCombo.SelectedItem is Service selectedService)
            {
                query = query.Where(a => a.ServiceID == selectedService.ID);
            }

            MasterAptList.ItemsSource = query.OrderBy(a => a.AppointmentDate).ToList();
        }

        private void Done_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.DataContext is Apointment apt)
            {
                if (!ConfirmationHelper.Confirm($"Отметить услугу «{apt.Service?.Name}» как выполненную?", "Подтверждение", Window.GetWindow(this)))
                    return;

                try
                {
                    apt.Status = "Выполнено";
                    Core.Context.SaveChanges();
                    MessageBox.Show("Услуга успешно оказана!");
                    RefreshData();
                }
                catch (Exception ex)
                {
                    Core.Context.Entry(apt).Reload();
                    MessageBox.Show("Ошибка при обновлении статуса: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void ServiceTypeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            RefreshData();
        }

        private void ResetFilter_Click(object sender, RoutedEventArgs e)
        {
            ServiceTypeCombo.SelectedItem = null;
            RefreshData();
        }

        private void ExitButton_Click(object sender, RoutedEventArgs e)
        {
            if (!ConfirmationHelper.ConfirmLogout(Window.GetWindow(this))) return;
            ShoppingCart.UnloadCurrentUser();
            NavigationService.Navigate(new AuthPage());
        }

        private void MasterProfilBut_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new ProfilePage(_master));
        }
    }
}
