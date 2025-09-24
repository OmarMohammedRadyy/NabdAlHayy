using System.ComponentModel.DataAnnotations;

namespace NabdAlHayy.Web.ViewModels
{
    public class LocationViewModel
    {
        public double? Latitude { get; set; }
        public double? Longitude { get; set; }
        public string? Address { get; set; }
        public bool IsLocationEnabled { get; set; }
    }

    public class HomeViewModel
    {
        public LocationViewModel Location { get; set; } = new();
        public List<StoreCategoryViewModel> StoreCategories { get; set; } = new();
        public List<StoreViewModel> NearbyStores { get; set; } = new();
        public List<ProductViewModel> FeaturedProducts { get; set; } = new();
        public List<ProductViewModel> PopularProducts { get; set; } = new();
    }

    public class StoreCategoryViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string NameArabic { get; set; } = string.Empty;
        public string IconUrl { get; set; } = string.Empty;
        public string ColorCode { get; set; } = string.Empty;
        public int StoreCount { get; set; }
    }

    public class StoreViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string ImageUrl { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public decimal DeliveryFee { get; set; }
        public int EstimatedDeliveryTime { get; set; }
        public double Distance { get; set; }
        public bool IsOpen { get; set; }
        public double Rating { get; set; }
        public int ReviewCount { get; set; }
    }

    public class ProductViewModel
    {
        public int Id { get; set; }
        public int StoreProductId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string NameArabic { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string ImageUrl { get; set; } = string.Empty;
        public string Brand { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public decimal? DiscountedPrice { get; set; }
        public string Unit { get; set; } = string.Empty;
        public decimal UnitSize { get; set; }
        public int StockQuantity { get; set; }
        public bool IsAvailable { get; set; }
        public bool IsFeatured { get; set; }
        public string StoreName { get; set; } = string.Empty;
        public int StoreId { get; set; }
        public double StoreDistance { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}