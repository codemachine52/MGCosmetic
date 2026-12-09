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
        private List<Apointment> _apointments = Core.Context?.Apointment.ToList();
        private List<Order> _orders = Core.Context?.Order.ToList();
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
                if (_apointments.Where(ap => ap.ClientID == _currentUser.ID).Any())
                {
                    AppointmentText.Visibility = Visibility.Visible;
                    AppointmentsList.Visibility = Visibility.Visible;
                    AppointmentsList.ItemsSource = _apointments
                    .Where(a => a.ClientID == _currentUser.ID)
                    .OrderByDescending(a => a.AppointmentDate)
                    .ToList();
                }
                else
                {
                    AppointmentText.Visibility = Visibility.Visible;
                    AppointmentText.Text = "У вас пока не было записей";
                }
                if (_orders.Where(or => or.ClientID == _currentUser.ID).Any())
                {
                    OrderHistoryText.Visibility = Visibility.Visible;
                    OrdersList.Visibility = Visibility.Visible;
                    OrdersList.ItemsSource = Core.Context.Order
                    .Where(o => o.ClientID == _currentUser.ID)
                    .OrderByDescending(o => o.OrderDate)
                    .ToList();
                }
                else
                {
                    OrderHistoryText.Visibility = Visibility.Visible;
                    OrderHistoryText.Text = "У вас пока не было заказов";
                }

            }
            if (_currentUser.RoleID == 2)
            {
                HistoryAppointmentText.Visibility = Visibility.Visible;
                HistoryAppointmentList.Visibility = Visibility.Visible;
                ButtonBack.Content = "Вернуться к записям";

                HistoryAppointmentList.ItemsSource = Core.Context.Apointment
                    .Where(a => a.MasterID == _currentUser.ID && a.Status == "Выполнено")
                    .OrderByDescending(a => a.AppointmentDate)
                    .ToList();
            }
            if (_currentUser.RoleID == 3 || _currentUser.RoleID == 4)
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
