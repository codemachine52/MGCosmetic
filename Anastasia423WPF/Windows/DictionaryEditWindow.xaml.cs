using System;
using System.Data.Entity;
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

            bool isNew = false;

            if (_currentItem is Manufacturer m)
            {
                m.Name = name;
                m.Country = CountryBox.Text.Trim();
                if (m.ID == 0)
                {
                    isNew = true;
                    Core.Context.Manufacturer.Add(m);
                }
            }
            else if (_currentItem is Anastasia423WPF.Type t)
            {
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
                MessageBox.Show("Ошибка при сохранении: " + ex.Message);
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e) => this.DialogResult = false;
    }
}
