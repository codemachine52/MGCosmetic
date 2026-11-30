using System.Windows;
using System.Windows.Input;
using Anastasia423WPF.Model;

namespace Anastasia423WPF.Windows
{
    public partial class ProductDetailsWindow : Window
    {
        public Product CurrentProduct { get; set; }
        public User CurrentUser { get; set; }

        public ProductDetailsWindow(Product product, User user)
        {
            InitializeComponent();
            CurrentProduct = product;
            CurrentUser = user;
            this.DataContext = CurrentProduct;

            MouseLeftButtonDown += (s, e) =>
            {
                if (e.ButtonState == MouseButtonState.Pressed)
                    DragMove();
            };
        }

        private void CloseBtn_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void AddToCartBtn_Click(object sender, RoutedEventArgs e)
        {
            if (CurrentUser == null)
            {
                MessageBox.Show("Авторизуйтесь для покупки!", "Внимание");
                return;
            }

            if (CurrentUser.RoleID != 1)
            {
                MessageBox.Show("Оформление покупок через корзину доступно только клиентам.", "Информация");
                return;
            }

            if (!ShoppingCart.Add(CurrentProduct, CurrentUser.ID))
            {
                MessageBox.Show($"Товара недостаточно на складе. В наличии: {CurrentProduct.Quantity} шт.");
                return;
            }

            MessageBox.Show($"{CurrentProduct.Name} добавлен в корзину!");
        }
    }
}
