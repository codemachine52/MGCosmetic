using System.Windows;
using System.Windows.Controls;
using Anastasia423WPF.Model;

namespace Anastasia423WPF.Pages
{
    public partial class MainHubPage : Page
    {
        private User _currentUser;

        public MainHubPage(User user)
        {
            InitializeComponent();
            _currentUser = user;
        }

        private void GoToShop_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new Catalog(_currentUser));
        }

        private void GoToServices_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new ServiceCatalogPage(_currentUser));
        }

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            if (!ConfirmationHelper.ConfirmLogout(Window.GetWindow(this))) return;
            ShoppingCart.UnloadCurrentUser();
            NavigationService.Navigate(new AuthPage());
        }
    }
}
