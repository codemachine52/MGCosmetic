using System;
using System.Data.Entity;
using System.Linq;
using System.Windows;

namespace Anastasia423WPF.Windows
{
    public partial class DictionaryEditWindow : Window
    {
        private object _currentItem;

        public DictionaryEditWindow(object item)
        {
            InitializeComponent();
            _currentItem = item;

            if (_currentItem is Manufacturer m)
            {
                this.Title = m.ID == 0 ? "Добавление производителя" : "Редактирование производителя";
                CountryStack.Visibility = Visibility.Visible;

                NameBox.Text = m.Name;
                CountryBox.Text = m.Country;
            }
            else if (_currentItem is Anastasia423WPF.Type t)
            {
                this.Title = t.ID == 0 ? "Добавление типа" : "Редактирование типа";
                CountryStack.Visibility = Visibility.Collapsed;

                NameBox.Text = t.Name;
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            string name = NameBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show("Введите название!");
                return;
            }

            if (name.Length > 50)
            {
                MessageBox.Show("Название не должно превышать 50 символов!");
                return;
            }

            bool isNew = false;

            if (_currentItem is Manufacturer m)
            {
                string country = CountryBox.Text.Trim();
                if (string.IsNullOrWhiteSpace(country))
                {
                    MessageBox.Show("Введите страну производителя!");
                    return;
                }

                if (country.Length > 50)
                {
                    MessageBox.Show("Название страны не должно превышать 50 символов!");
                    return;
                }

                bool duplicate = Core.Context.Manufacturer
                    .AsNoTracking()
                    .Any(x => x.ID != m.ID && x.Name.ToLower() == name.ToLower());

                if (duplicate)
                {
                    MessageBox.Show("Производитель с таким названием уже существует!");
                    return;
                }

                m.Name = name;
                m.Country = country;
                if (m.ID == 0)
                {
                    isNew = true;
                    Core.Context.Manufacturer.Add(m);
                }
            }
            else if (_currentItem is Anastasia423WPF.Type t)
            {
                bool duplicate = Core.Context.Type
                    .AsNoTracking()
                    .Any(x => x.ID != t.ID && x.Name.ToLower() == name.ToLower());

                if (duplicate)
                {
                    MessageBox.Show("Тип товара с таким названием уже существует!");
                    return;
                }

                t.Name = name;
                if (t.ID == 0)
                {
                    isNew = true;
                    Core.Context.Type.Add(t);
                }
            }

            try
            {
                Core.Context.SaveChanges();
                this.DialogResult = true;
            }
            catch (Exception ex)
            {
                if (isNew)
                {
                    Core.Context.Entry(_currentItem).State = EntityState.Detached;
                }
                else
                {
                    Core.Context.Entry(_currentItem).Reload();
                }
                MessageBox.Show("Ошибка при сохранении: " + ex.Message);
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e) => this.DialogResult = false;
    }
}
