using System;
using System.Linq;
using System.Windows;
using Anastasia423WPF.Model;

namespace Anastasia423WPF.Windows
{
    public partial class ForgotPasswordWindow : Window
    {
        private User _user;

        public ForgotPasswordWindow()
        {
            InitializeComponent();
        }

        private void CheckUserAndShowPasswordBoxes()
        {
            string login = LoginText.Text.Trim();
            string phone = PhoneNumberText.Text.Trim();

            if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(phone))
            {
                HideBox();
                return;
            }

            try
            {
                var usInDb = Core.Context.User.FirstOrDefault(u => u.Login == login);
                if (usInDb == null)
                {
                    HideBox();
                    MessageBox.Show("Пользователя с таким логином нет в базе! Попробуйте еще раз.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                Core.Context.Entry(usInDb).Reload();

                if (string.Equals(phone, usInDb.Phone?.Trim(), StringComparison.Ordinal))
                {
                    _user = usInDb;
                    VisibleBox();
                }
                else
                {
                    HideBox();
                    MessageBox.Show("Неверно введен номер телефона! Попробуйте еще раз.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                HideBox();
                MessageBox.Show("Ошибка подключения к базе данных: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void VisibleBox()
        {
            PasswordEnterText.Visibility = Visibility.Visible;
            NewPasswordText.Visibility = Visibility.Visible;
            ConfirmPasswordEnterText.Visibility = Visibility.Visible;
            NewPasswordConfirmText.Visibility = Visibility.Visible;
            SendRequest.Visibility = Visibility.Visible;
        }

        private void HideBox()
        {
            _user = null;
            PasswordEnterText.Visibility = Visibility.Collapsed;
            NewPasswordText.Visibility = Visibility.Collapsed;
            ConfirmPasswordEnterText.Visibility = Visibility.Collapsed;
            NewPasswordConfirmText.Visibility = Visibility.Collapsed;
            SendRequest.Visibility = Visibility.Collapsed;
        }

        private void LoginText_LostFocus(object sender, RoutedEventArgs e) => CheckUserAndShowPasswordBoxes();

        private void PhoneNumberText_LostFocus(object sender, RoutedEventArgs e) => CheckUserAndShowPasswordBoxes();

        private void SendRequest_Click(object sender, RoutedEventArgs e)
        {
            if (_user == null)
            {
                MessageBox.Show("Сначала введите корректные логин и номер телефона.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string newPass = NewPasswordText.Password;
            string confirmPass = NewPasswordConfirmText.Password;

            if (string.IsNullOrWhiteSpace(newPass) || newPass.Length < 4)
            {
                MessageBox.Show("Пароль должен содержать минимум 4 символа.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (newPass != confirmPass)
            {
                MessageBox.Show("Пароли не совпадают!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                _user.Password = PasswordHelper.HashPassword(newPass);
                Core.Context.SaveChanges();
                MessageBox.Show("Пароль успешно изменен!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                this.DialogResult = true;
            }
            catch (Exception ex)
            {
                Core.Context.Entry(_user).Reload();
                MessageBox.Show("Ошибка при сохранении пароля: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void GoBack_Click(object sender, RoutedEventArgs e)
        {
            if (!ConfirmationHelper.ConfirmBack(this)) return;
            this.DialogResult = false;
        }
    }
}
