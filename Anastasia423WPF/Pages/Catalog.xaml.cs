using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Navigation;
using Anastasia423WPF.Model;

namespace Anastasia423WPF.Pages
{
    public partial class Catalog : Page
    {
        public User user { get; set; }
        private bool _filtersLoaded;

        public Catalog()
        {
            InitializeComponent();
            LoadFilters();
            _filtersLoaded = true;
            Loaded += (s, e) => UpdateProducts();
        }

        public Catalog(User us) : this()
        {
            user = us;
            this.DataContext = user;
            TypeCombo.Visibility = Visibility.Visible;
            SortCombo.Visibility = Visibility.Visible;
            ManufCombo.Visibility = Visibility.Visible;
            if (user != null)
            {
                AuthUser.ToolTip = $"Профиль ({user.FIO})";

                if (ShoppingCart.CurrentUserId != user.ID)

                {
                    ShoppingCart.LoadForUser(user.ID);
                }

                if (user.RoleID == 1)
                {
                    CartBtn.Visibility = Visibility.Visible;
                }

                if (user.RoleID == 3 || user.RoleID == 4)
                {
                    AdminPanelBtn.Visibility = Visibility.Visible;
                }
            }
        }

        private void LoadFilters()
        {
            SortCombo.Items.Add("Без сортировки");
            SortCombo.Items.Add("По оценке (Сначала высокие)");
            SortCombo.Items.Add("По оценке (Сначала низкие)");
            SortCombo.Items.Add("По цене (По возрастанию)");
            SortCombo.Items.Add("По цене (По убыванию)");
            SortCombo.Items.Add("По количеству (По возрастанию)");
            SortCombo.Items.Add("По количеству (По убыванию)");
            SortCombo.SelectedIndex = 0;
            try
            {
                var types = Core.Context.Type.ToList();
                types.Insert(0, new Type { ID = 0, Name = "Все типы" });
                TypeCombo.ItemsSource = types;
                TypeCombo.SelectedIndex = 0;

                var manufs = Core.Context.Manufacturer.ToList();
                manufs.Insert(0, new Manufacturer { ID = 0, Name = "Все производители" });
                ManufCombo.ItemsSource = manufs;
                ManufCombo.SelectedIndex = 0;
            }
            catch(Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных из БД: {ex.Message}", "Ошибка загрузки данных", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
        }

        private void UpdateProducts()
        {
            if (!_filtersLoaded) return;

            try
            {
                var currentProducts = Core.Context.Product.Where(p => p.IsActive).ToList();

                if (!string.IsNullOrWhiteSpace(SearchBox.Text))
                {
                    string query = SearchBox.Text.Trim().ToLower();
                    currentProducts = currentProducts.Where(p => p.Name != null && p.Name.ToLower().Contains(query)).ToList();
                }

                if (TypeCombo.SelectedIndex > 0 && TypeCombo.SelectedItem is Type selectedType)
                {
                    currentProducts = currentProducts.Where(p => p.TypeID == selectedType.ID).ToList();
                }

                if (ManufCombo.SelectedIndex > 0 && ManufCombo.SelectedItem is Manufacturer selectedManuf)
                {
                    currentProducts = currentProducts.Where(p => p.ManufacturerID == selectedManuf.ID).ToList();
                }

                if (SortCombo.SelectedIndex == 1)
                    currentProducts = currentProducts.OrderByDescending(p => p.Rating).ToList();
                else if (SortCombo.SelectedIndex == 2)
                    currentProducts = currentProducts.OrderBy(p => p.Rating).ToList();
                else if (SortCombo.SelectedIndex == 3)
                    currentProducts = currentProducts.OrderBy(p => p.PriceWithDiscount).ToList();
                else if (SortCombo.SelectedIndex == 4)
                    currentProducts = currentProducts.OrderByDescending(p => p.PriceWithDiscount).ToList();
                else if (SortCombo.SelectedIndex == 5)
                    currentProducts = currentProducts.OrderBy(p => p.Quantity).ToList();
                else if (SortCombo.SelectedIndex == 6)
                    currentProducts = currentProducts.OrderByDescending(p => p.Quantity).ToList();




                ProductsList.ItemsSource = currentProducts;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных из БД: {ex.Message}", "Ошибка загрузки данных", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
        }

        private void Filter_Changed(object sender, SelectionChangedEventArgs e) => UpdateProducts();
        private void Filter_Changed(object sender, TextChangedEventArgs e) => UpdateProducts();

        private void AddToCart_Click(object sender, RoutedEventArgs e)
        {
            if (user == null)
            {
                MessageBox.Show("Для добавления товара в корзину необходимо авторизоваться!", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                NavigationService.Navigate(new AuthPage());
                return;
            }

            if (user.RoleID != 1)
            {
                MessageBox.Show("Оформление покупок через корзину доступно только клиентам.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var button = sender as Button;
            var product = button?.DataContext as Product;
            if (product == null) return;

            if (!ShoppingCart.Add(product, user.ID))
            {
                MessageBox.Show($"Товара «{product.Name}» недостаточно на складе. В наличии: {product.Quantity} шт.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            MessageBox.Show($"Товар «{product.Name}» добавлен в корзину!", "Успех");
        }

        private void ProductsList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (ProductsList.SelectedItem is Product selectedProduct)
            {
                var detailsWindow = new Windows.ProductDetailsWindow(selectedProduct, user)
                {
                    Owner = Window.GetWindow(this)
                };
                detailsWindow.ShowDialog();
            }
        }

        private void AuthUser_Click(object sender, RoutedEventArgs e)
        {
            if (user == null)
                NavigationService.Navigate(new AuthPage());
            else
                NavigationService.Navigate(new ProfilePage(user));
        }

        private void CartBtn_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new CartPage(user));
        }

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            if (!ConfirmationHelper.ConfirmBack(Window.GetWindow(this))) return;

            if (user != null)
            {
                if (user.RoleID == 1) NavigationService.Navigate(new MainHubPage(user));
                else NavigationService.Navigate(new StartPage(user));
            }
            else
            {
                NavigationService.Navigate(new StartPage());
            }
        }

        private void AdminPanelBtn_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new AdminPage(user));
        }
    }
}
