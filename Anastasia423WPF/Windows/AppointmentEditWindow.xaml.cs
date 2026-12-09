using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Anastasia423WPF.Windows
{
    public partial class AppointmentEditWindow : Window
    {
        public DateTime SelectedDateTime => AptDatePicker.SelectedDate ?? DateTime.Now;
        public User SelectedClient => ClientCombo.SelectedItem as User;
        public User SelectedMaster => MasterCombo.SelectedItem as User;
        public Service SelectedService => ServiceCombo.SelectedItem as Service;
        public string SelectedPayment => (PaymentCombo.SelectedItem as ComboBoxItem)?.Content.ToString();

        public AppointmentEditWindow(Apointment existingApt = null)
        {
            InitializeComponent();

            AptDatePicker.DisplayDateStart = DateTime.Today;

            ClientCombo.ItemsSource = Core.Context.User.Where(u => u.RoleID == 1 && u.Status != "Freeze").ToList();
            ServiceCombo.ItemsSource = Core.Context.Service.ToList();
            ServiceCombo.SelectionChanged += ServiceCombo_SelectionChanged;

            if (existingApt != null)
            {
                Title = "Редактирование записи";
                SaveBtn.Content = "Сохранить";

                AptDatePicker.SelectedDate = existingApt.AppointmentDate;
                ClientCombo.SelectedItem = existingApt.User;
                ServiceCombo.SelectedItem = existingApt.Service;

                LoadMastersForService(existingApt.Service, existingApt.User1);

                foreach (ComboBoxItem item in PaymentCombo.Items)
                {
                    if (item.Content.ToString() == existingApt.PaymentWay)
                    {
                        PaymentCombo.SelectedItem = item;
                        break;
                    }
                }
            }
            else
            {
                Title = "Новая запись";
                AptDatePicker.SelectedDate = DateTime.Today;
                PaymentCombo.SelectedIndex = 0;
                LoadMastersForService(null, null);
            }
        }

        private void ServiceCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            LoadMastersForService(ServiceCombo.SelectedItem as Service, MasterCombo.SelectedItem as User);
        }

        private void LoadMastersForService(Service service, User preferredMaster)
        {
            var masters = service != null
                ? Core.Context.Service_Master
                    .Where(sm => sm.ServiceID == service.ID && sm.User.RoleID == 2 && sm.User.Status != "Freeze")
                    .Select(sm => sm.User)
                    .Distinct()
                    .ToList()
                : Core.Context.User.Where(u => u.RoleID == 2 && u.Status != "Freeze").ToList();

            if (masters.Count == 0)
            {
                masters = Core.Context.User.Where(u => u.RoleID == 2 && u.Status != "Freeze").ToList();
            }

            MasterCombo.ItemsSource = masters;

            if (preferredMaster != null)
            {
                MasterCombo.SelectedItem = masters.FirstOrDefault(m => m.ID == preferredMaster.ID);
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (AptDatePicker.SelectedDate == null)
            {
                MessageBox.Show("Выберите дату записи!");
                return;
            }

            if (AptDatePicker.SelectedDate.Value.Date < DateTime.Today)
            {
                MessageBox.Show("Нельзя создать запись на прошедшую дату!");
                return;
            }

            if (ClientCombo.SelectedItem == null || MasterCombo.SelectedItem == null ||
                ServiceCombo.SelectedItem == null || PaymentCombo.SelectedItem == null)
            {
                MessageBox.Show("Заполните все поля!");
                return;
            }

            this.DialogResult = true;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
    }
}
