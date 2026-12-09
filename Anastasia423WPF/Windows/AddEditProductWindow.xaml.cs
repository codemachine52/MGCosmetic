using System;
using System.Data.Entity;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using Anastasia423WPF.Model;
using Microsoft.Win32;

namespace Anastasia423WPF.Windows
{
    public partial class AddEditProductWindow : Window
    {
        private Product _currentProduct = new Product();
        private bool _isEdit = false;
        private string _selectedNewImageFile;
        private bool _clearImage;

        public AddEditProductWindow(Product selectedProduct)
        {
            InitializeComponent();

            ComboManufacturer.ItemsSource = Core.Context.Manufacturer.ToList();
            ComboType.ItemsSource = Core.Context.Type.ToList();

            if (selectedProduct != null)
            {
                _currentProduct = selectedProduct;
                _isEdit = true;
                Title = "Редактирование товара";

                TxtName.Text = _currentProduct.Name;
                TxtPrice.Text = _currentProduct.Price.ToString(CultureInfo.CurrentCulture);
                TxtDiscount.Text = _currentProduct.Discount.ToString(CultureInfo.CurrentCulture);
                ComboManufacturer.SelectedValue = _currentProduct.ManufacturerID;
                ComboType.SelectedValue = _currentProduct.TypeID;
            }
            else
            {
                Title = "Добавление товара";
            }

            UpdateImagePreview();
        }

        private void UpdateImagePreview()
        {
            if (_clearImage)
            {
                ImgPreview.Source = ProductImageHelper.Load(null);
                TxtImagePath.Text = "Фото не выбрано";
                ClearPhotoBtn.IsEnabled = false;
                return;
            }

            if (!string.IsNullOrWhiteSpace(_selectedNewImageFile))
            {
                ImgPreview.Source = ProductImageHelper.LoadFromDisk(_selectedNewImageFile);
                TxtImagePath.Text = Path.GetFileName(_selectedNewImageFile);
                TxtImagePath.ToolTip = _selectedNewImageFile;
                ClearPhotoBtn.IsEnabled = true;
                return;
            }

            if (!string.IsNullOrWhiteSpace(_currentProduct.Image))
            {
                ImgPreview.Source = ProductImageHelper.Load(_currentProduct.Image);
                TxtImagePath.Text = _currentProduct.Image;
                TxtImagePath.ToolTip = _currentProduct.Image;
                ClearPhotoBtn.IsEnabled = true;
            }
            else
            {
                ImgPreview.Source = ProductImageHelper.Load(null);
                TxtImagePath.Text = "Фото не выбрано";
                TxtImagePath.ToolTip = null;
                ClearPhotoBtn.IsEnabled = false;
            }
        }

        private void ChoosePhotoBtn_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "Выберите изображение товара",
                Filter = "Изображения (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp"
            };

            string initialDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ProductImageHelper.ImagesFolderName);
            if (Directory.Exists(initialDir))
            {
                dialog.InitialDirectory = initialDir;
            }

            if (dialog.ShowDialog(this) == true)
            {
                _selectedNewImageFile = dialog.FileName;
                _clearImage = false;
                UpdateImagePreview();
            }
        }

        private void ClearPhotoBtn_Click(object sender, RoutedEventArgs e)
        {
            _selectedNewImageFile = null;
            _clearImage = true;
            UpdateImagePreview();
        }

        private void SaveBtn_Click(object sender, RoutedEventArgs e)
        {
            string name = TxtName.Text.Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show("Введите название товара!");
                return;
            }

            if (name.Length > 50)
            {
                MessageBox.Show("Название товара не должно превышать 50 символов!");
                return;
            }

            string priceRaw = TxtPrice.Text.Trim().Replace(',', '.');
            if (!decimal.TryParse(priceRaw, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal price) || price <= 0)
            {
                MessageBox.Show("Введите корректную цену больше нуля!");
                return;
            }

            double discount = 0;
            if (!string.IsNullOrWhiteSpace(TxtDiscount.Text))
            {
                string discRaw = TxtDiscount.Text.Trim().Replace(',', '.');
                if (!double.TryParse(discRaw, NumberStyles.Number, CultureInfo.InvariantCulture, out discount) || discount < 0 || discount > 100)
                {
                    MessageBox.Show("Скидка должна быть числом от 0 до 100!");
                    return;
                }
            }

            if (ComboManufacturer.SelectedValue == null || ComboType.SelectedValue == null)
            {
                MessageBox.Show("Выберите производителя и тип товара!");
                return;
            }

            try
            {
                if (_clearImage)
                {
                    _currentProduct.Image = string.Empty;
                }
                else if (!string.IsNullOrWhiteSpace(_selectedNewImageFile))
                {
                    _currentProduct.Image = ProductImageHelper.ImportImage(_selectedNewImageFile);
                }
                else if (_currentProduct.Image == null)
                {
                    _currentProduct.Image = string.Empty;
                }

                _currentProduct.Name = name;
                _currentProduct.Price = price;
                _currentProduct.Discount = discount;
                _currentProduct.ManufacturerID = (int)ComboManufacturer.SelectedValue;
                _currentProduct.TypeID = (int)ComboType.SelectedValue;

                if (!_isEdit)
                {
                    _currentProduct.IsActive = true;
                    _currentProduct.Description = _currentProduct.Description ?? string.Empty;
                    Core.Context.Product.Add(_currentProduct);
                }

                Core.Context.SaveChanges();
                MessageBox.Show("Данные успешно сохранены!");
                this.DialogResult = true;
            }
            catch (Exception ex)
            {
                if (!_isEdit)
                {
                    Core.Context.Entry(_currentProduct).State = EntityState.Detached;
                }
                else
                {
                    Core.Context.Entry(_currentProduct).Reload();
                }
                MessageBox.Show("Ошибка при сохранении: " + ex.Message);
            }
        }

        private void CancelBtn_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
        }
    }
}
