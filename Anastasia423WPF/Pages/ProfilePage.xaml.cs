using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Anastasia423WPF.Model;
using Anastasia423WPF.Windows;

namespace Anastasia423WPF.Pages
{
    public partial class ProfilePage : Page
    {
        private User _currentUser;

        public ProfilePage(User user)
        {
            InitializeComponent();
            _currentUser = user;
            DataContext = _currentUser;

            LoadData();
        }

        private void LoadData()
        {
            if (_currentUser.RoleID == 1)
            {
                var clientAppointments = Core.Context.Apointment
                    .Where(a => a.ClientID == _currentUser.ID)
                    .OrderByDescending(a => a.AppointmentDate)
                    .ToList();

                AppointmentText.Visibility = Visibility.Visible;
                if (clientAppointments.Count > 0)
                {
                    AppointmentsList.Visibility = Visibility.Visible;
                    AppointmentsList.ItemsSource = clientAppointments;
                }
                else
                {
                    AppointmentText.Text = "У вас пока не было записей";
                }

                var clientOrders = Core.Context.Order
                    .Where(o => o.ClientID == _currentUser.ID)
                    .OrderByDescending(o => o.OrderDate)
                    .ToList();

                OrderHistoryText.Visibility = Visibility.Visible;
                if (clientOrders.Count > 0)
                {
                    OrdersList.Visibility = Visibility.Visible;
                    OrdersList.ItemsSource = clientOrders;
                }
                else
                {
                    OrderHistoryText.Text = "У вас пока не было заказов";
                }
            }
            else if (_currentUser.RoleID == 2)
            {
                ButtonBack.Content = "Вернуться к записям";

                var masterAppointments = Core.Context.Apointment
                    .Where(a => a.MasterID == _currentUser.ID && a.Status == "Выполнено")
                    .OrderByDescending(a => a.AppointmentDate)
                    .ToList();

                HistoryAppointmentText.Visibility = Visibility.Visible;
                if (masterAppointments.Count > 0)
                {
                    HistoryAppointmentList.Visibility = Visibility.Visible;
                    HistoryAppointmentList.ItemsSource = masterAppointments;
                }
                else
                {
                    HistoryAppointmentText.Text = "У вас пока не было выполненных услуг";
                }
            }
            else if (_currentUser.RoleID == 3 || _currentUser.RoleID == 4)
            {
                ButtonBack.Content = "Вернуться к работе";
            }
        }

        private void OrdersList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (OrdersList.SelectedItem is Order selectedOrder)
            {
                var details = new OrderDetailsWindow(selectedOrder) { Owner = Window.GetWindow(this) };
                details.ShowDialog();
            }
        }

        private void AppointmentsList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (AppointmentsList.SelectedItem is Apointment selectedApt)
            {
                var details = new ServiceDetailsWindow(selectedApt) { Owner = Window.GetWindow(this) };
                details.ShowDialog();
            }
        }

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            if (!ConfirmationHelper.ConfirmLogout(Window.GetWindow(this))) return;
            ShoppingCart.UnloadCurrentUser();
            NavigationService.Navigate(new AuthPage());
        }

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            if (!ConfirmationHelper.ConfirmBack(Window.GetWindow(this))) return;
            if (_currentUser.RoleID == 1)
            {
                NavigationService.Navigate(new Catalog(_currentUser));
            }
            else if (_currentUser.RoleID == 2)
            {
                NavigationService.Navigate(new MasterCabinetPage(_currentUser));
            }
            else if (_currentUser.RoleID == 3)
            {
                NavigationService.Navigate(new ManagerPage(_currentUser));
            }
            else if (_currentUser.RoleID == 4)
            {
                NavigationService.Navigate(new AdminPage(_currentUser));
            }
        }
    }
}
