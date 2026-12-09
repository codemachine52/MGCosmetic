using System;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Anastasia423WPF.Model;

namespace Anastasia423WPF.Pages
{
    public partial class ServiceBookingPage : Page
    {
        private Service _selectedService;
        private User _currentUser;

        public ServiceBookingPage(Service service, User user)
        {
            InitializeComponent();
            _selectedService = service;
            _currentUser = user;

            TxtServiceName.Text = _selectedService.Name;

            // Загружаем мастеров, закреплённых за выбранной услугой в Service_Master
            var masters = Core.Context.Service_Master
                .Where(sm => sm.ServiceID == _selectedService.ID && sm.User.RoleID == 2 && sm.User.Status != "Freeze")
                .Select(sm => sm.User)
                .Distinct()
                .ToList();

            // Если в Service_Master для услуги ещё не назначены мастера — показываем всех активных мастеров
            if (masters.Count == 0)
            {
                masters = Core.Context.User
                    .Where(u => u.RoleID == 2 && u.Status != "Freeze")
                    .ToList();
            }

            ComboMasters.ItemsSource = masters;
            DatePick.DisplayDateStart = DateTime.Today;
            DatePick.SelectedDate = DateTime.Today;
        }

        private void ConfirmBooking_Click(object sender, RoutedEventArgs e)
        {
            if (ComboMasters.SelectedItem == null || DatePick.SelectedDate == null)
            {
                MessageBox.Show("Пожалуйста, выберите мастера и дату записи!", "Ошибка записи", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (DatePick.SelectedDate.Value.Date < DateTime.Today)
            {
                MessageBox.Show("Нельзя записаться на прошедшую дату!", "Ошибка записи", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string comment = TxtComment.Text?.Trim();
            if (!string.IsNullOrEmpty(comment) && comment.Length > 150)
            {
                MessageBox.Show("Комментарий не должен превышать 150 символов!", "Ошибка записи", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var appointment = new Apointment
            {
                ServiceID = _selectedService.ID,
                ClientID = _currentUser.ID,
                MasterID = (int)ComboMasters.SelectedValue,
                AppointmentDate = DatePick.SelectedDate.Value,
                Status = "Ожидание",
                PaymentWay = "На месте",
                Comment = string.IsNullOrEmpty(comment) ? null : comment
            };

            try
            {
                Core.Context.Apointment.Add(appointment);
                Core.Context.SaveChanges();

                MessageBox.Show("Вы успешно записаны на услугу!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                NavigationService.GoBack();
            }
            catch (Exception ex)
            {
                Core.Context.Entry(appointment).State = EntityState.Detached;
                MessageBox.Show("Ошибка при сохранении: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            if (!ConfirmationHelper.ConfirmBack(Window.GetWindow(this),
                    "Вы уверены, что хотите вернуться назад? Введённые данные записи не сохранятся."))
            {
                return;
            }

            NavigationService.GoBack();
        }
    }
}
