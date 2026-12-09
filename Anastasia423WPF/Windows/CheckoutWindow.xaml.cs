using System;
using System.Windows;
using System.Windows.Controls;

namespace Anastasia423WPF.Windows
{
    public partial class CheckoutWindow : Window
    {
        public DateTime SelectedDate { get; private set; }
        public string SelectedPayment { get; private set; }

        public CheckoutWindow(decimal totalSum)
        {
            InitializeComponent();

            TotalSumTxt.Text = $"{totalSum:N0} ₽";

            OrderDatePicker.DisplayDateStart = DateTime.Today;
            OrderDatePicker.DisplayDateEnd = DateTime.Today.AddDays(7);
            OrderDatePicker.SelectedDate = DateTime.Today;
        }

        private void Confirm_Click(object sender, RoutedEventArgs e)
        {
            if (OrderDatePicker.SelectedDate == null)
            {
                MessageBox.Show("Пожалуйста, выберите дату получения заказа.");
                return;
            }

            DateTime picked = OrderDatePicker.SelectedDate.Value.Date;
            if (picked < DateTime.Today || picked > DateTime.Today.AddDays(7))
            {
                MessageBox.Show("Дата получения заказа должна быть в пределах ближайших 7 дней!", "Неверная дата",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var paymentItem = PaymentCombo.SelectedItem as ComboBoxItem;
            if (paymentItem == null)
            {
                MessageBox.Show("Пожалуйста, выберите способ оплаты.");
                return;
            }

            SelectedDate = picked;
            SelectedPayment = paymentItem.Content.ToString();
            this.DialogResult = true;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
        }
    }
}
