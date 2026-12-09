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
                SupplyGrid.ItemsSource = Core.Context.SupplyOrder.OrderByDescending(s => s.OrderDate).ToList();
                ManufacturersGrid.ItemsSource = Core.Context.Manufacturer.ToList();
                TypesGrid.ItemsSource = Core.Context.Type.ToList();
                UsersGrid.ItemsSource = Core.Context.User.ToList();

                this.DataContext = this;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при загрузке данных: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // --- УПРАВЛЕНИЕ РОЛЯМИ И СТАТУСАМИ ---
        private void RoleCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var combo = sender as ComboBox;
            if (combo == null || !combo.IsDropDownOpen) return;

            var selectedUser = combo.DataContext as User;
            var newRole = combo.SelectedItem as Role;

            if (selectedUser == null || newRole == null) return;

            // 1. Запрет лишать прав администратора самого себя
            if (selectedUser.ID == _currentUser.ID && newRole.ID != 4)
            {
                MessageBox.Show("Вы не можете лишить прав администратора самого себя!", "Запрещено", MessageBoxButton.OK, MessageBoxImage.Warning);
                Core.Context.Entry(selectedUser).Reload();
                LoadData();
                return;
            }

            // 2. Запрет менять роль мастера, если у него есть активные записи клиентов
            var dbRoleId = Core.Context.User
                .AsNoTracking()
                .Where(u => u.ID == selectedUser.ID)
                .Select(u => u.RoleID)
                .FirstOrDefault();

            if (dbRoleId == 2 && newRole.ID != 2)
            {
                bool hasActiveAppointments = Core.Context.Apointment
                    .AsNoTracking()
                    .Any(a => a.MasterID == selectedUser.ID && a.Status != "Выполнено" && a.Status != "Отменен");

                if (hasActiveAppointments)
                {
                    MessageBox.Show("Нельзя изменить роль мастера, пока у него есть незавершённые записи клиентов!", "Запрещено", MessageBoxButton.OK, MessageBoxImage.Warning);
                    Core.Context.Entry(selectedUser).Reload();
                    LoadData();
                    return;
                }
            }

            try
            {
                selectedUser.RoleID = newRole.ID;
                Core.Context.SaveChanges();
            }
            catch (Exception ex)
            {
                Core.Context.Entry(selectedUser).Reload();
                LoadData();
                MessageBox.Show("Ошибка при смене роли: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ChangeUserStatus_Click(object sender, RoutedEventArgs e)
        {
            if (UsersGrid.SelectedItem is User selectedUser)
            {
                if (selectedUser.ID == _currentUser.ID)
                {
                    MessageBox.Show("Вы не можете заморозить сами себя!", "Запрещено", MessageBoxButton.OK, MessageBoxImage.Warning);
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
                // Нельзя удалять товар, если он присутствует в заказах клиентов
                bool usedInOrders = Core.Context.Product_Order
                    .AsNoTracking()
                    .Any(po => po.ProductID == selected.ID);

                if (usedInOrders)
                {
                    MessageBox.Show(
                        $"Нельзя удалить товар «{selected.Name}», так как он уже присутствует в заказах клиентов!",
                        "Удаление запрещено",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    return;
                }

                // Нельзя удалять товар, если он фигурирует в поставках
                bool usedInSupplies = Core.Context.SupplyOrder_Product
                    .AsNoTracking()
                    .Any(sp => sp.ProductID == selected.ID);

                if (usedInSupplies)
                {
                    MessageBox.Show(
                        $"Нельзя удалить товар «{selected.Name}», так как он фигурирует в заказах поставщикам!",
                        "Удаление запрещено",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    return;
                }

                if (!ConfirmationHelper.Confirm($"Удалить товар «{selected.Name}»?", "Подтверждение", Window.GetWindow(this)))
                    return;

                try
                {
                    Core.Context.Product.Remove(selected);
                    Core.Context.SaveChanges();
                    ShoppingCart.RemoveProductEverywhere(selected.ID);
                    LoadData();
                }
                catch (Exception ex)
                {
                    Core.Context.Entry(selected).State = EntityState.Unchanged;
                    MessageBox.Show("Нельзя удалить товар, так как на него ссылаются записи в базе данных.\n" + ex.Message,
                        "Ошибка удаления", MessageBoxButton.OK, MessageBoxImage.Error);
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
                try
                {
                    Core.Context.Entry(selected).Reload();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка обновления данных поставки: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                if (selected.Status == "Получен")
                {
                    MessageBox.Show("Эта поставка уже принята!");
                    LoadData();
                    return;
                }

                var lines = Core.Context.SupplyOrder_Product
                    .Include(sp => sp.Product)
                    .Where(sp => sp.SupplyOrderID == selected.ID)
                    .ToList();

                if (lines.Count == 0)
                {
                    MessageBox.Show("В выбранной поставке нет товаров!");
                    return;
                }

                if (ConfirmationHelper.Confirm($"Принять поставку №{selected.ID}? Товары будут добавлены на склад.", "Подтверждение", Window.GetWindow(this)))
                {
                    try
                    {
                        foreach (var line in lines)
                        {
                            if (line.Product != null)
                            {
                                Core.Context.Entry(line.Product).Reload();
                                line.Product.Quantity += line.Quantity;
                            }
                        }

                        selected.Status = "Получен";
                        Core.Context.SaveChanges();
                        LoadData();
                    }
                    catch (Exception ex)
                    {
                        Core.Context.Entry(selected).Reload();
                        foreach (var line in lines)
                        {
                            if (line.Product != null)
                                Core.Context.Entry(line.Product).Reload();
                        }
                        MessageBox.Show("Ошибка при приёмке поставки: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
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
                var linkedProducts = Core.Context.Product
                    .AsNoTracking()
                    .Where(p => p.ManufacturerID == selected.ID)
                    .Select(p => p.Name)
                    .ToList();

                if (linkedProducts.Count > 0)
                {
                    MessageBox.Show(
                        $"Нельзя удалить производителя «{selected.Name}», так как к нему привязаны товары ({linkedProducts.Count} шт.):\n" +
                        string.Join(", ", linkedProducts.Take(5)) + (linkedProducts.Count > 5 ? "..." : ""),
                        "Удаление запрещено",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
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
                    MessageBox.Show("Нельзя удалить производителя, так как он привязан к товарам!",
                        "Удаление запрещено", MessageBoxButton.OK, MessageBoxImage.Warning);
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
                var linkedProducts = Core.Context.Product
                    .AsNoTracking()
                    .Where(p => p.TypeID == selected.ID)
                    .Select(p => p.Name)
                    .ToList();

                if (linkedProducts.Count > 0)
                {
                    MessageBox.Show(
                        $"Нельзя удалить тип «{selected.Name}», так как он используется в товарах ({linkedProducts.Count} шт.):\n" +
                        string.Join(", ", linkedProducts.Take(5)) + (linkedProducts.Count > 5 ? "..." : ""),
                        "Удаление запрещено",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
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
                    MessageBox.Show("Нельзя удалить тип, так как он используется в товарах!",
                        "Удаление запрещено", MessageBoxButton.OK, MessageBoxImage.Warning);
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
