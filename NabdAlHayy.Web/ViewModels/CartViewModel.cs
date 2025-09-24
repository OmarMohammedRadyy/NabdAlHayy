using NabdAlHayy.Web.Models;

namespace NabdAlHayy.Web.ViewModels
{
    public class CartViewModel
    {
        public List<CartItemViewModel> Items { get; set; } = new();
        public decimal SubTotal { get; set; }
        public decimal DeliveryFee { get; set; }
        public decimal Total { get; set; }
        public int ItemCount { get; set; }
        public Dictionary<int, string> StoreNames { get; set; } = new();
    }

    public class CartItemViewModel
    {
        public int StoreProductId { get; set; }
        public int StoreId { get; set; }
        public string StoreName { get; set; } = string.Empty;
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string ProductImage { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal DiscountedPrice { get; set; }
        public decimal TotalPrice { get; set; }
        public string Unit { get; set; } = string.Empty;
        public decimal UnitSize { get; set; }
        public bool IsAvailable { get; set; } = true;
        public int StockQuantity { get; set; }
    }
}