using System;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Anastasia423WPF.Model;
using Anastasia423WPF.Windows;

namespace Anastasia423WPF.Pages
{
    public partial class ManagerPage : Page
    {
        private User _currentUser;

        public ManagerPage(User user)
        {
            InitializeComponent();
            _currentUser = user;
            LoadData();
        }

        private void LoadData()
        {
            OrdersGrid.ItemsSource = Core.Context.Order.ToList();
            AppointmentsGrid.ItemsSource = Core.Context.Apointment.ToList();
        }

        // --- ЛОГИКА ЗАКАЗОВ ---

        private void IssueOrderBtn_Click(object sender, RoutedEventArgs e)
        {
            if (OrdersGrid.SelectedItem is Order selectedOrder)
            {
                if (selectedOrder.Status == "Выдан")
                {
                    MessageBox.Show("Заказ уже выдан!");
                    return;
                }

                var client = Core.Context.User.FirstOrDefault(u => u.ID == selectedOrder.ClientID);
                if (client != null && client.Status == "Freeze")
                {
                    MessageBox.Show("Невозможно выдать заказ: аккаунт клиента заморожен!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                selectedOrder.Status = "Выдан";
                selectedOrder.ReceiveDate = DateTime.Now;

                Core.Context.SaveChanges();
                MessageBox.Show("Заказ успешно выдан клиенту!");
                LoadData();
            }
            else
            {
                MessageBox.Show("Выберите заказ из списка!");
            }
        }

        private void ViewDetails_Click(object sender, RoutedEventArgs e)
        {
            if (OrdersGrid.SelectedItem is Order selectedOrder)
            {
                var details = new OrderDetailsWindow(selectedOrder) { Owner = Window.GetWindow(this) };
                details.ShowDialog();
            }
            else
            {
                MessageBox.Show("Выберите заказ из списка!");
            }
        }

        // --- ЛОГИКА ЗАПИСЕЙ ---

        private void AddApt_Click(object sender, RoutedEventArgs e)
        {
            var editWin = new AppointmentEditWindow { Owner = Window.GetWindow(this) };

            if (editWin.ShowDialog() == true)
            {
                Apointment newApt = new Apointment
                {
                    AppointmentDate = editWin.SelectedDateTime,
                    ClientID = editWin.SelectedClient.ID,
                    MasterID = editWin.SelectedMaster.ID,
                    ServiceID = editWin.SelectedService.ID,
                    PaymentWay = editWin.SelectedPayment,
                    Status = "Запланирована"
                };

                try
                {
                    Core.Context.Apointment.Add(newApt);
                    Core.Context.SaveChanges();
                    LoadData();
                }
                catch (Exception ex)
                {
                    Core.Context.Entry(newApt).State = EntityState.Detached;
                    MessageBox.Show("Ошибка: " + ex.Message);
                }
            }
        }

        private void EditApt_Click(object sender, RoutedEventArgs e)
        {
            if (AppointmentsGrid.SelectedItem is Apointment selectedApt)
            {
                var editWin = new AppointmentEditWindow(selectedApt) { Owner = Window.GetWindow(this) };

                if (editWin.ShowDialog() == true)
                {
                    try
                    {
                        selectedApt.AppointmentDate = editWin.SelectedDateTime;
                        selectedApt.ClientID = editWin.SelectedClient.ID;
                        selectedApt.MasterID = editWin.SelectedMaster.ID;
                        selectedApt.ServiceID = editWin.SelectedService.ID;
                        selectedApt.PaymentWay = editWin.SelectedPayment;

                        Core.Context.SaveChanges();
                        MessageBox.Show($"Запись №{selectedApt.ID} успешно обновлена!");
                        LoadData();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Ошибка при обновлении: " + ex.Message);
                    }
                }
            }
            else
            {
                MessageBox.Show("Выберите запись из списка!");
            }
        }

        private void CancelApt_Click(object sender, RoutedEventArgs e)
        {
            if (AppointmentsGrid.SelectedItem is Apointment selectedApt)
            {
                if (selectedApt.Status == "Отменен")
                {
                    MessageBox.Show("Запись уже отменена.");
                    return;
                }

                if (selectedApt.Status == "Выполнено")
                {
                    MessageBox.Show("Нельзя отменить уже выполненную запись.");
                    return;
                }

                if (!ConfirmationHelper.Confirm("Отменить выбранную запись?", "Подтверждение", Window.GetWindow(this)))
                    return;

                selectedApt.Status = "Отменен";
                Core.Context.SaveChanges();
                MessageBox.Show("Запись отменена");
                LoadData();
            }
            else
            {
                MessageBox.Show("Выберите запись из списка!");
            }
        }

        private void DeleteApt_Click(object sender, RoutedEventArgs e)
        {
            if (AppointmentsGrid.SelectedItem is Apointment selectedApt)
            {
                if (ConfirmationHelper.Confirm("Удалить запись безвозвратно?", "Подтверждение", Window.GetWindow(this)))
                {
                    Core.Context.Apointment.Remove(selectedApt);
                    Core.Context.SaveChanges();
                    MessageBox.Show("Запись удалена");
                    LoadData();
                }
            }
            else
            {
                MessageBox.Show("Выберите запись из списка!");
            }
        }

        private void ExitButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new AdminPage(_currentUser));
        }

        private void ExitAccButton_Click(object sender, RoutedEventArgs e)
        {
            if (!ConfirmationHelper.ConfirmLogout(Window.GetWindow(this))) return;
            ShoppingCart.UnloadCurrentUser();
            NavigationService.Navigate(new AuthPage());
        }

        private void ManagerProfilBut_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new ProfilePage(_currentUser));
        }

        private void SalesReport_Click(object sender, RoutedEventArgs e)
        {
            var win = new SalesReportWindow { Owner = Window.GetWindow(this) };
            win.ShowDialog();
        }
    }
}
