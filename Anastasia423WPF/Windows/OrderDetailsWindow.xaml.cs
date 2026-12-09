using System.Data.Entity;
using System.Linq;
using System.Windows;

namespace Anastasia423WPF.Windows
{
    public partial class OrderDetailsWindow : Window
    {
        public OrderDetailsWindow(Order selectedOrder)
        {
            InitializeComponent();

            var orderItems = Core.Context.Product_Order
                .Include(po => po.Product)
                .Where(po => po.OrderID == selectedOrder.ID)
                .ToList();

            decimal total = orderItems
                .Where(po => po.Product != null)
                .Sum(po => po.Product.PriceWithDiscount * po.CountProd);

            OrderNumberTxt.Text = $"Заказ №{selectedOrder.ID}";
            OrderDateTxt.Text = $"Дата оформления: {selectedOrder.OrderDate:dd.MM.yyyy}";
            TotalPriceTxt.Text = $"Сумма заказа: {total:N0} ₽";

            OrderItemsList.ItemsSource = orderItems;
        }

        private void Close_Click(object sender, RoutedEventArgs e) => this.Close();
    }
}
