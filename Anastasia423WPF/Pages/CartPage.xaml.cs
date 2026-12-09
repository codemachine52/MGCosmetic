using System;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Anastasia423WPF.Model;
using Anastasia423WPF.Windows;

namespace Anastasia423WPF.Pages
{
    public partial class CartPage : Page
    {
        private User _currentUser;

        public CartPage(User user)
        {
            InitializeComponent();
            _currentUser = user;
            ShoppingCart.LoadForUser(_currentUser.ID);
            RefreshCart();
        }

        private void RefreshCart()
        {
            CartList.ItemsSource = null;
            CartList.ItemsSource = ShoppingCart.Items;

            decimal total = ShoppingCart.Items.Sum(p => p.PriceWithDiscount * p.CountProd);
            TotalSumText.Text = $"{total:N0} ₽";
        }

        private void PlusBtn_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.DataContext is Product product)
            {
                if (!ShoppingCart.Increment(product))
                {
                    MessageBox.Show($"На складе доступно только {product.Quantity} шт.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                RefreshCart();
            }
        }

        private void MinusBtn_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.DataContext is Product product && product.CountProd > 1)
            {
                ShoppingCart.Decrement(product);
                RefreshCart();
            }
        }

        private void RemoveBtn_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.DataContext is Product product)
            {
                ShoppingCart.Remove(product);
                RefreshCart();
            }
        }

        private void Order_Click(object sender, RoutedEventArgs e)
        {
            if (ShoppingCart.Items.Count == 0)
            {
                MessageBox.Show("Корзина пуста!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            foreach (var item in ShoppingCart.Items.ToList())
            {
                try
                {
                    Core.Context.Entry(item).Reload();
                }
                catch
                {
                    ShoppingCart.Remove(item);
                    RefreshCart();
                    MessageBox.Show($"Товар «{item.Name}» больше недоступен и был удалён из корзины.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (!item.IsActive)
                {
                    ShoppingCart.Remove(item);
                    RefreshCart();
                    MessageBox.Show($"Товар «{item.Name}» снят с продажи и был удалён из корзины.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (item.CountProd <= 0 || item.CountProd > item.Quantity)
                {
                    MessageBox.Show($"Товара «{item.Name}» недостаточно на складе. В наличии: {item.Quantity} шт.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
            }

            decimal total = ShoppingCart.Items.Sum(p => p.PriceWithDiscount * p.CountProd);

            CheckoutWindow checkout = new CheckoutWindow(total)
            {
                Owner = Window.GetWindow(this)
            };

            if (checkout.ShowDialog() == true)
            {
                Order newOrder = new Order
                {
                    ClientID = _currentUser.ID,
                    OrderDate = DateTime.Now,
                    DelieveryDate = checkout.SelectedDate,
                    PaymentWay = checkout.SelectedPayment,
                    Status = "Новый",
                    ReceiveDate = checkout.SelectedDate
                };

                try
                {
                    foreach (var item in ShoppingCart.Items)
                    {
                        newOrder.Product_Order.Add(new Product_Order
                        {
                            ProductID = item.ID,
                            CountProd = item.CountProd
                        });
                        item.Quantity -= item.CountProd;
                    }

                    Core.Context.Order.Add(newOrder);
                    Core.Context.SaveChanges();

                    MessageBox.Show($"Заказ №{newOrder.ID} успешно оформлен!");
                    ShoppingCart.ClearCurrentUser();
                    NavigationService.GoBack();
                }
                catch (Exception ex)
                {
                    Core.Context.Entry(newOrder).State = EntityState.Detached;
                    foreach (var item in ShoppingCart.Items)
                    {
                        try { Core.Context.Entry(item).Reload(); } catch { }
                    }
                    MessageBox.Show("Ошибка сохранения: " + ex.Message);
                }
            }
        }

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            if (!ConfirmationHelper.ConfirmBack(Window.GetWindow(this))) return;
            NavigationService.GoBack();
        }
    }
}
