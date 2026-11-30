using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Anastasia423WPF.Model;
using Anastasia423WPF.Windows;

namespace Anastasia423WPF.Pages
{
    public partial class AdminPage : Page
    {
        private User _currentUser;
        public List<Role> AllRoles { get; set; }

        public AdminPage(User user)
        {
            InitializeComponent();
            _currentUser = user;

            if (_currentUser.RoleID != 4)
            {
                UsersTab.Visibility = Visibility.Collapsed;
                DeleteManufacturerBtn.Visibility = Visibility.Collapsed;
                DeleteTypeBtn.Visibility = Visibility.Collapsed;
                DeleteProductBut.Visibility = Visibility.Collapsed;
                BackBtn.Content = "Назад к записям";
            }

            LoadData();
        }

        private void LoadData()
        {
            try
            {
                AllRoles = Core.Context.Role.ToList();
                ProductsGrid.ItemsSource = Core.Context.Product.ToList();
                SupplyGrid.ItemsSource = Core.Context.SupplyOrder.ToList();
                ManufacturersGrid.ItemsSource = Core.Context.Manufacturer.ToList();
                TypesGrid.ItemsSource = Core.Context.Type.ToList();
                UsersGrid.ItemsSource = Core.Context.User.ToList();

                this.DataContext = this;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при загрузке данных: " + ex.Message);
            }
        }

        // --- УПРАВЛЕНИЕ РОЛЯМИ И СТАТУСАМИ ---
        private void RoleCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var combo = sender as ComboBox;
            if (combo == null || !combo.IsDropDownOpen) return;

            var selectedUser = combo.DataContext as User;
            var newRole = combo.SelectedItem as Role;

            if (selectedUser != null && newRole != null)
            {
                if (selectedUser.ID == _currentUser.ID && newRole.ID != 4)
                {
                    MessageBox.Show("Вы не можете лишить прав администратора самого себя!");
                    LoadData();
                    return;
                }

                selectedUser.RoleID = newRole.ID;
                Core.Context.SaveChanges();
            }
        }

        private void ChangeUserStatus_Click(object sender, RoutedEventArgs e)
        {
            if (UsersGrid.SelectedItem is User selectedUser)
            {
                if (selectedUser.ID == _currentUser.ID)
                {
                    MessageBox.Show("Вы не можете заморозить сами себя!");
                    return;
                }

                var window = new ChangeUserStatusWindow(selectedUser) { Owner = Window.GetWindow(this) };
                if (window.ShowDialog() == true)
                {
                    LoadData();
                }
            }
            else
            {
                MessageBox.Show("Выберите пользователя из списка!");
            }
        }

        // --- ТОВАРЫ ---
        private void AddProduct_Click(object sender, RoutedEventArgs e)
        {
            var win = new AddEditProductWindow(null) { Owner = Window.GetWindow(this) };
            if (win.ShowDialog() == true) LoadData();
        }

        private void EditProduct_Click(object sender, RoutedEventArgs e)
        {
            if (ProductsGrid.SelectedItem is Product selected)
            {
                var win = new AddEditProductWindow(selected) { Owner = Window.GetWindow(this) };
                if (win.ShowDialog() == true) LoadData();
            }
            else
            {
                MessageBox.Show("Выберите товар из списка!");
            }
        }

        private void DeleteProduct_Click(object sender, RoutedEventArgs e)
        {
            if (ProductsGrid.SelectedItem is Product selected)
            {
                if (ConfirmationHelper.Confirm($"Удалить товар «{selected.Name}»?", "Подтверждение", Window.GetWindow(this)))
                {
                    try
                    {
                        ShoppingCart.RemoveProductEverywhere(selected.ID);
                        Core.Context.Product_Order.RemoveRange(Core.Context.Product_Order.Where(p => p.ProductID == selected.ID).ToList());
                        Core.Context.SupplyOrder_Product.RemoveRange(Core.Context.SupplyOrder_Product.Where(p => p.ProductID == selected.ID).ToList());
                        Core.Context.Product.Remove(selected);
                        Core.Context.SaveChanges();
                        LoadData();
                    }
                    catch (Exception ex)
                    {
                        Core.Context.Entry(selected).State = EntityState.Unchanged;
                        MessageBox.Show("Ошибка при удалении товара: " + ex.Message);
                    }
                }
            }
            else
            {
                MessageBox.Show("Выберите товар из списка!");
            }
        }

        // --- ПОСТАВКИ ---
        private void AddSupplyOrder_Click(object sender, RoutedEventArgs e)
        {
            var win = new SupplyOrderWindow { Owner = Window.GetWindow(this) };
            if (win.ShowDialog() == true) LoadData();
        }

        private void ReceiveSupply_Click(object sender, RoutedEventArgs e)
        {
            if (SupplyGrid.SelectedItem is SupplyOrder selected)
            {
                if (selected.Status == "Получен")
                {
                    MessageBox.Show("Эта поставка уже принята!");
                    return;
                }

                if (ConfirmationHelper.Confirm($"Принять поставку №{selected.ID}? Товары будут добавлены на склад.", "Подтверждение", Window.GetWindow(this)))
                {
                    foreach (var line in selected.SupplyOrder_Product)
                    {
                        Core.Context.Entry(line.Product).Reload();
                        line.Product.Quantity += line.Quantity;
                    }

                    selected.Status = "Получен";
                    Core.Context.SaveChanges();
                    LoadData();
                }
            }
            else
            {
                MessageBox.Show("Выберите заказ поставщику из списка!");
            }
        }

        // --- ПРОИЗВОДИТЕЛИ ---
        private void AddManufacturer_Click(object sender, RoutedEventArgs e)
        {
            var win = new DictionaryEditWindow(new Manufacturer()) { Owner = Window.GetWindow(this) };
            if (win.ShowDialog() == true) LoadData();
        }

        private void EditManufacturer_Click(object sender, RoutedEventArgs e)
        {
            if (ManufacturersGrid.SelectedItem is Manufacturer selected)
            {
                var win = new DictionaryEditWindow(selected) { Owner = Window.GetWindow(this) };
                if (win.ShowDialog() == true) LoadData();
            }
            else
            {
                MessageBox.Show("Выберите производителя из списка!");
            }
        }

        private void DeleteManufacturer_Click(object sender, RoutedEventArgs e)
        {
            if (ManufacturersGrid.SelectedItem is Manufacturer selected)
            {
                if (Core.Context.Product.Any(p => p.ManufacturerID == selected.ID))
                {
                    MessageBox.Show("Нельзя удалить производителя, так как он привязан к товарам!");
                    return;
                }

                if (!ConfirmationHelper.Confirm($"Удалить производителя «{selected.Name}»?", "Подтверждение", Window.GetWindow(this)))
                    return;

                try
                {
                    Core.Context.Manufacturer.Remove(selected);
                    Core.Context.SaveChanges();
                    LoadData();
                }
                catch
                {
                    Core.Context.Entry(selected).State = EntityState.Unchanged;
                    MessageBox.Show("Нельзя удалить производителя, так как он привязан к товарам!");
                }
            }
            else
            {
                MessageBox.Show("Выберите производителя из списка!");
            }
        }

        // --- ТИПЫ ---
        private void AddType_Click(object sender, RoutedEventArgs e)
        {
            var win = new DictionaryEditWindow(new Anastasia423WPF.Type()) { Owner = Window.GetWindow(this) };
            if (win.ShowDialog() == true) LoadData();
        }

        private void EditType_Click(object sender, RoutedEventArgs e)
        {
            if (TypesGrid.SelectedItem is Anastasia423WPF.Type selected)
            {
                var win = new DictionaryEditWindow(selected) { Owner = Window.GetWindow(this) };
                if (win.ShowDialog() == true) LoadData();
            }
            else
            {
                MessageBox.Show("Выберите тип из списка!");
            }
        }

        private void DeleteType_Click(object sender, RoutedEventArgs e)
        {
            if (TypesGrid.SelectedItem is Anastasia423WPF.Type selected)
            {
                if (Core.Context.Product.Any(p => p.TypeID == selected.ID))
                {
                    MessageBox.Show("Нельзя удалить тип, так как он используется в товарах!");
                    return;
                }

                if (!ConfirmationHelper.Confirm($"Удалить тип «{selected.Name}»?", "Подтверждение", Window.GetWindow(this)))
                    return;

                try
                {
                    Core.Context.Type.Remove(selected);
                    Core.Context.SaveChanges();
                    LoadData();
                }
                catch
                {
                    Core.Context.Entry(selected).State = EntityState.Unchanged;
                    MessageBox.Show("Нельзя удалить тип, так как он используется в записях!");
                }
            }
            else
            {
                MessageBox.Show("Выберите тип из списка!");
            }
        }

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            if (!ConfirmationHelper.ConfirmBack(Window.GetWindow(this))) return;
            if (NavigationService.CanGoBack)
            {
                NavigationService.GoBack();
            }
            else
            {
                NavigationService.Navigate(new AuthPage());
            }
        }

        private void AdminProfileBut_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new ProfilePage(_currentUser));
        }

        private void SalesReport_Click(object sender, RoutedEventArgs e)
        {
            var win = new SalesReportWindow { Owner = Window.GetWindow(this) };
            win.ShowDialog();
        }
    }
}
