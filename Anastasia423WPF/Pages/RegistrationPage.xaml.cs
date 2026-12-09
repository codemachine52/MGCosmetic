using System;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Anastasia423WPF.Model;

namespace Anastasia423WPF.Pages
{
    public partial class RegistrationPage : Page
    {
        public RegistrationPage()
        {
            InitializeComponent();
        }

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            if (!ConfirmationHelper.ConfirmBack(Window.GetWindow(this))) return;
            NavigationService.Navigate(new AuthPage());
        }

        private void LoginText_LostFocus(object sender, RoutedEventArgs e) => ValidateLogin();
        private void PassText_LostFocus(object sender, RoutedEventArgs e) => ValidatePassword();
        private void PassVerificText_LostFocus(object sender, RoutedEventArgs e) => ValidatePasswordMatch();
        private void FIOText_LostFocus(object sender, RoutedEventArgs e) => ValidateFIO();
        private void PhoneText_LostFocus(object sender, RoutedEventArgs e) => ValidatePhone();

        private void ShowError(TextBlock errorBlock, Control input, string message)
        {
            errorBlock.Text = message;
            errorBlock.Visibility = Visibility.Visible;
            input.BorderBrush = Brushes.Red;
            input.BorderThickness = new Thickness(2);
        }

        private void HideError(TextBlock errorBlock, Control input)
        {
            errorBlock.Visibility = Visibility.Collapsed;
            input.ClearValue(Control.BorderBrushProperty);
            input.ClearValue(Control.BorderThicknessProperty);
        }

        private bool ValidateLogin()
        {
            string login = LoginText.Text.Trim();

            if (string.IsNullOrWhiteSpace(login))
            {
                ShowError(LoginError, LoginText, "Логин не может быть пустым");
                return false;
            }

            if (login.Length > 50)
            {
                ShowError(LoginError, LoginText, "Логин не может быть длиннее 50 символов");
                return false;
            }

            bool hasLetter = false;
            foreach (char c in login)
            {
                if (!char.IsLetterOrDigit(c))
                {
                    ShowError(LoginError, LoginText, "Логин может содержать только буквы и цифры!");
                    return false;
                }
                if (char.IsLetter(c))
                {
                    hasLetter = true;
                }
            }

            if (!hasLetter)
            {
                ShowError(LoginError, LoginText, "Логин не может содержать только цифры! Придумайте другой.");
                return false;
            }

            try
            {
                bool exists = Core.Context.User.AsNoTracking().Any(u => u.Login == login);
                if (exists)
                {
                    ShowError(LoginError, LoginText, "Этот логин уже занят");
                    return false;
                }
            }
            catch (Exception ex)
            {
                ShowError(LoginError, LoginText, "Нет связи с БД: " + ex.Message);
                return false;
            }

            HideError(LoginError, LoginText);
            return true;
        }

        private bool ValidatePassword()
        {
            if (string.IsNullOrWhiteSpace(PassText.Password))
            {
                ShowError(PassError, PassText, "Пароль не может быть пустым");
                return false;
            }
            if (PassText.Password.Length < 4)
            {
                ShowError(PassError, PassText, "Пароль слишком короткий (минимум 4 символа)");
                return false;
            }
            HideError(PassError, PassText);

            if (!string.IsNullOrEmpty(PassVerificText.Password))
                ValidatePasswordMatch();

            return true;
        }

        private bool ValidatePasswordMatch()
        {
            if (PassText.Password != PassVerificText.Password)
            {
                ShowError(PassVerificError, PassVerificText, "Пароли не совпадают");
                return false;
            }
            HideError(PassVerificError, PassVerificText);
            return true;
        }

        private bool ValidateFIO()
        {
            string fio = FIOText.Text.Trim();
            if (string.IsNullOrWhiteSpace(fio))
            {
                ShowError(FIOError, FIOText, "Укажите ваше ФИО");
                return false;
            }
            if (fio.Length > 255)
            {
                ShowError(FIOError, FIOText, "ФИО не должно превышать 255 символов");
                return false;
            }
            HideError(FIOError, FIOText);
            return true;
        }

        private bool ValidatePhone()
        {
            string cleanPhone = PhoneText.Text.Trim();
            if (string.IsNullOrWhiteSpace(cleanPhone))
            {
                ShowError(PhoneError, PhoneText, "Укажите номер телефона");
                return false;
            }

            string digits = cleanPhone.StartsWith("+") ? cleanPhone.Substring(1) : cleanPhone;
            bool isPhoneValid = digits.Length == 11 && digits.All(char.IsDigit);

            if (!isPhoneValid)
            {
                ShowError(PhoneError, PhoneText, "Формат: 11 цифр или '+' и 11 цифр (напр. +79991234567)");
                return false;
            }

            HideError(PhoneError, PhoneText);
            return true;
        }

        private void RegistrUser_Click(object sender, RoutedEventArgs e)
        {
            bool isValid = ValidateLogin() & ValidatePassword() & ValidatePasswordMatch() & ValidateFIO() & ValidatePhone();

            if (!isValid)
            {
                MessageBox.Show("Пожалуйста, исправьте ошибки в подсвеченных полях.", "Ошибка заполнения", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var newUser = new User
            {
                Login = LoginText.Text.Trim(),
                Password = PasswordHelper.HashPassword(PassText.Password),
                FIO = FIOText.Text.Trim(),
                Phone = PhoneText.Text.Trim(),
                RoleID = 1,
                Rating = 0.0,
                Status = "Active"
            };

            try
            {
                Core.Context.User.Add(newUser);
                Core.Context.SaveChanges();

                MessageBox.Show("Вы успешно зарегистрированы!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                ShoppingCart.LoadForUser(newUser.ID);

                NavigationService.Navigate(new Catalog(newUser));
            }
            catch (Exception ex)
            {
                Core.Context.Entry(newUser).State = EntityState.Detached;
                MessageBox.Show($"Ошибка при сохранении в базу данных: {ex.Message}", "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
