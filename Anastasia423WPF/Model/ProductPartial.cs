using System.Windows;
using System.Windows.Media;
using Anastasia423WPF.Model;

namespace Anastasia423WPF
{
    public partial class Product
    {
        public bool HasDiscount => Discount > 0;
        public bool HasBigDiscount => Discount > 15;
        public Visibility DiscountVisibility => HasDiscount ? Visibility.Visible : Visibility.Collapsed;
        public int CountProd { get; set; } = 1;
        public decimal PriceWithDiscount => Price * (1 - (decimal)Discount / 100);
        public string StockText => Quantity > 0 ? $"В наличии: {Quantity} шт." : "Нет в наличии";
        public ImageSource DisplayImage => ProductImageHelper.Load(Image);
    }
}