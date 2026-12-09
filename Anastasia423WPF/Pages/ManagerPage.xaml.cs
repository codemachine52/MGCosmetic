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
            try
            {
                OrdersGrid.ItemsSource = Core.Context.Order.OrderByDescending(o => o.OrderDate).ToList();
                AppointmentsGrid.ItemsSource = Core.Context.Apointment.OrderByDescending(a => a.AppointmentDate).ToList();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при загрузке данных: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // --- ЛОГИКА ЗАКАЗОВ ---

        private void IssueOrderBtn_Click(object sender, RoutedEventArgs e)
        {
            if (OrdersGrid.SelectedItem is Order selectedOrder)
            {
                try
                {
                    Core.Context.Entry(selectedOrder).Reload();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка обновления данных заказа: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                if (selectedOrder.Status == "Выдан")
                {
                    MessageBox.Show("Заказ уже выдан!");
                    LoadData();
                    return;
                }

                if (selectedOrder.Status == "Отменен")
                {
                    MessageBox.Show("Невозможно выдать отменённый заказ!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var client = Core.Context.User.AsNoTracking().FirstOrDefault(u => u.ID == selectedOrder.ClientID);
                if (client != null && client.Status == "Freeze")
                {
                    MessageBox.Show("Невозможно выдать заказ: аккаунт клиента заморожен!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                if (!ConfirmationHelper.Confirm($"Выдать заказ №{selectedOrder.ID} клиенту?", "Подтверждение выдачи", Window.GetWindow(this)))
                    return;

                try
                {
                    selectedOrder.Status = "Выдан";
                    selectedOrder.ReceiveDate = DateTime.Now;

                    Core.Context.SaveChanges();
                    MessageBox.Show("Заказ успешно выдан клиенту!");
                    LoadData();
                }
                catch (Exception ex)
                {
                    Core.Context.Entry(selectedOrder).Reload();
                    MessageBox.Show("Ошибка при выдаче заказа: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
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
                Core.Context.Entry(selectedApt).Reload();

                if (selectedApt.Status == "Выполнено" || selectedApt.Status == "Отменен")
                {
                    MessageBox.Show($"Нельзя редактировать запись со статусом «{selectedApt.Status}»!", "Запрещено", MessageBoxButton.OK, MessageBoxImage.Warning);
                    LoadData();
                    return;
                }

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
                        Core.Context.Entry(selectedApt).Reload();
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
                Core.Context.Entry(selectedApt).Reload();

                if (selectedApt.Status == "Отменен")
                {
                    MessageBox.Show("Запись уже отменена.");
                    LoadData();
                    return;
                }

                if (selectedApt.Status == "Выполнено")
                {
                    MessageBox.Show("Нельзя отменить уже выполненную запись.");
                    LoadData();
                    return;
                }

                if (!ConfirmationHelper.Confirm("Отменить выбранную запись?", "Подтверждение", Window.GetWindow(this)))
                    return;

                try
                {
                    selectedApt.Status = "Отменен";
                    Core.Context.SaveChanges();
                    MessageBox.Show("Запись отменена");
                    LoadData();
                }
                catch (Exception ex)
                {
                    Core.Context.Entry(selectedApt).Reload();
                    MessageBox.Show("Ошибка при отмене записи: " + ex.Message);
                }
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
                Core.Context.Entry(selectedApt).Reload();

                if (selectedApt.Status == "Выполнено")
                {
                    MessageBox.Show("Нельзя удалить уже выполненную запись — она относится к истории оказанных услуг!",
                        "Удаление запрещено", MessageBoxButton.OK, MessageBoxImage.Warning);
                    LoadData();
                    return;
                }

                if (ConfirmationHelper.Confirm("Удалить запись безвозвратно?", "Подтверждение", Window.GetWindow(this)))
                {
                    try
                    {
                        Core.Context.Apointment.Remove(selectedApt);
                        Core.Context.SaveChanges();
                        MessageBox.Show("Запись удалена");
                        LoadData();
                    }
                    catch (Exception ex)
                    {
                        Core.Context.Entry(selectedApt).State = EntityState.Unchanged;
                        MessageBox.Show("Ошибка при удалении записи: " + ex.Message);
                    }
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
