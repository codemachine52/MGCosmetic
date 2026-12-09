using Anastasia423WPF.Model;
using Anastasia423WPF.Windows;
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;

namespace Anastasia423WPF.Pages
{
    /// <summary>
    /// Логика взаимодействия для AuthPage.xaml
    /// </summary>
    public partial class AuthPage : Page
    {
        public User user { get; set; }

        public AuthPage()
        {
            InitializeComponent();
        }

        public AuthPage(User us) : this()
        {
            if (us != null)
            {
                user = us;
                LoginText.Text = user.Login;
            }
        }

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!Core.Context.Database.Exists())
                {
                    MessageBox.Show($"Ошибка загрузки данных из БД!", "Ошибка загрузки данных", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
                NavigationService.Navigate(new Catalog());
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных из БД: {ex.Message}", "Ошибка загрузки данных", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Registr_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new RegistrationPage());
        }

        private void Enter_Click(object sender, RoutedEventArgs e)
        {
            string login = LoginText.Text.Trim();
            string password = PassText.Password;
            if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Введите логин и пароль!", "Ошибка входа", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            try
            {
                if (!Core.Context.Database.Exists())
                {
                    MessageBox.Show($"Ошибка загрузки данных из БД!", "Ошибка загрузки данных", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных из БД: {ex.Message}", "Ошибка загрузки данных", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // После 3 неверных паролей подряд вход возможен только после прохождения капчи
            if (LoginAttemptTracker.IsCaptchaRequired(login) && !PassCaptcha(login))
            {
                return;
            }

            if (AuthUser(login, PassText.Password))
            {
                LoginAttemptTracker.Reset(login);

                if (user.Status == "Freeze")
                {
                    MessageBox.Show("Ваш аккаунт заблокирован администратором.", "Ошибка доступа", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                ShoppingCart.LoadForUser(user.ID);



                MessageBox.Show("Успешный вход!", "Успешный вход", MessageBoxButton.OK, MessageBoxImage.Information);
                if (user.RoleID == 2) // Мастер
                {
                    NavigationService.Navigate(new MasterCabinetPage(user));
                }
                else if (user.RoleID == 4) // Администратор
                {
                    NavigationService.Navigate(new AdminPage(user));
                }
                else if (user.RoleID == 3) // Менеджер
                {
                    NavigationService.Navigate(new ManagerPage(user));
                }
                else // Клиент
                {
                    NavigationService.Navigate(new MainHubPage(user));
                }
            }
            else
            {
                // Третья неверная попытка подряд — сразу показываем капчу
                if (LoginAttemptTracker.IsCaptchaRequired(login))
                {
                    PassCaptcha(login);
                }
            }
        }

        /// <summary>
        /// Показывает окно с примером. Возвращает true, если пример решён верно
        /// (счётчик неудачных попыток при этом сбрасывается).
        /// </summary>
        private bool PassCaptcha(string login)
        {
            var captcha = new CaptchaWindow { Owner = Window.GetWindow(this) };

            if (captcha.ShowDialog() == true)
            {
                LoginAttemptTracker.Reset(login);
                return true;
            }

            return false;
        }

        public bool AuthUser(string login, string password)
        {
            if(string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Ошибка! Заполните все поля!", "Ошибка заполнения полей", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
            var usInDB = Core.Context.User.FirstOrDefault(u => u.Login == login);
            if (usInDB == null)
            {
                MessageBox.Show("Пользователь с таким логином не найден!", "Ошибка входа", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            if (PasswordHelper.VerifyPassword(password, usInDB.Password))
            {
                user = usInDB;
                return true;
            }

            // Неверный пароль — запоминаем попытку (после 3-й понадобится капча)
            LoginAttemptTracker.RegisterFailure(login);
            MessageBox.Show("Введён неверный пароль! Проверьте правильность введенных данных", "Ошибка входа", MessageBoxButton.OK, MessageBoxImage.Error);
            return false;
        }

        private void Forgot_Click(object sender, RoutedEventArgs e)
        {
            var forg = new ForgotPasswordWindow { Owner = Window.GetWindow(this) };
            forg.ShowDialog();
        }
    }
}
