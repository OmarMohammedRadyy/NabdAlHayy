using NabdAlHayy.Web.Models;

namespace NabdAlHayy.Web.ViewModels
{
    // Missing ViewModels
    public class OrdersManagementViewModel
    {
        public List<OrderViewModel> Orders { get; set; } = new List<OrderViewModel>();
        public List<StoreViewModel> Stores { get; set; } = new List<StoreViewModel>();
        public List<UserViewModel> AvailableDrivers { get; set; } = new List<UserViewModel>();
        public int TotalOrders { get; set; }
        public int CompletedOrders { get; set; }
        public int PendingOrders { get; set; }
        public decimal AverageOrderValue { get; set; }
        public int CurrentPage { get; set; } = 1;
        public int TotalPages { get; set; } = 1;
    }

    public class OrderViewModel
    {
        public string Id { get; set; }
        public string OrderNumber { get; set; }
        public string CustomerName { get; set; }
        public string CustomerPhone { get; set; }
        public string StoreName { get; set; }
        public decimal TotalAmount { get; set; }
        public OrderStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public string DriverName { get; set; }
        public string DeliveryAddress { get; set; }
    }

    public class StoreViewModelAdmin
    {
        public string Id { get; set; }
        public string Name { get; set; }
    }

    public class UserViewModel
    {
        public string Id { get; set; }
        public string FullName { get; set; }
        public string PhoneNumber { get; set; }
    }

    public class CategoryViewModel
    {
        public string Id { get; set; }
        public string Name { get; set; }
    }
    public class AdminDashboardViewModel
    {
        // Order Statistics
        public int TotalOrders { get; set; }
        public int TodayOrders { get; set; }
        public int ThisMonthOrders { get; set; }
        public int PendingOrders { get; set; }

        // Revenue Statistics
        public decimal TotalRevenue { get; set; }
        public decimal TodayRevenue { get; set; }
        public decimal ThisMonthRevenue { get; set; }

        // User Statistics
        public int TotalUsers { get; set; }
        public int TodayRegistrations { get; set; }
        public int ActiveStores { get; set; }
        public int ActiveDrivers { get; set; }

        // Recent Data
        public List<AdminOrderSummaryViewModel> RecentOrders { get; set; } = new();
        public List<AdminStoreSummaryViewModel> TopStores { get; set; } = new();
        public List<AdminStatusDistributionViewModel> OrderStatusDistribution { get; set; } = new();
    }

    public class AdminOrderSummaryViewModel
    {
        public int Id { get; set; }
        public string OrderNumber { get; set; } = string.Empty;
        public string CustomerName { get; set; } = string.Empty;
        public string CustomerEmail { get; set; } = string.Empty;
        public decimal TotalAmount { get; set; }
        public OrderStatus Status { get; set; }
        public DateTime OrderDate { get; set; }
        public int StoreCount { get; set; }
    }

    public class AdminStoreSummaryViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int OrderCount { get; set; }
        public decimal Revenue { get; set; }
    }

    public class AdminStatusDistributionViewModel
    {
        public string Status { get; set; } = string.Empty;
        public int Count { get; set; }
        public double Percentage { get; set; }
    }

    public class AdminUserListViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public UserType UserType { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? LastLoginAt { get; set; }
        public int OrderCount { get; set; }
    }

    public class AdminStoreListViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public string OwnerName { get; set; } = string.Empty;
        public string OwnerEmail { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public int ProductCount { get; set; }
        public int OrderCount { get; set; }
        public decimal Revenue { get; set; }
    }

    public class AdminOrderListViewModel
    {
        public int Id { get; set; }
        public string OrderNumber { get; set; } = string.Empty;
        public string CustomerName { get; set; } = string.Empty;
        public string CustomerEmail { get; set; } = string.Empty;
        public string CustomerPhone { get; set; } = string.Empty;
        public decimal TotalAmount { get; set; }
        public decimal DeliveryFee { get; set; }
        public OrderStatus Status { get; set; }
        public PaymentStatus PaymentStatus { get; set; }
        public DateTime OrderDate { get; set; }
        public DateTime? EstimatedDeliveryTime { get; set; }
        public DateTime? ActualDeliveryTime { get; set; }
        public string? DriverName { get; set; }
        public string DeliveryAddress { get; set; } = string.Empty;
        public int ItemCount { get; set; }
        public int StoreCount { get; set; }
    }

    public class AdminProductListViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string NameArabic { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public string Brand { get; set; } = string.Empty;
        public string ImageUrl { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public int StoreCount { get; set; }
        public decimal MinPrice { get; set; }
        public decimal MaxPrice { get; set; }
        public int TotalStock { get; set; }
    }

    // Store Partner ViewModels
    public class StoreDashboardViewModel
    {
        public Store Store { get; set; }
        public int TodayOrders { get; set; }
        public int ThisMonthOrders { get; set; }
        public double OrdersGrowth { get; set; }
        public decimal TodayRevenue { get; set; }
        public decimal ThisMonthRevenue { get; set; }
        public double RevenueGrowth { get; set; }
        public int TotalProducts { get; set; }
        public int ActiveProducts { get; set; }
        public int PendingOrders { get; set; }
        public IEnumerable<dynamic> RecentOrders { get; set; } = new List<dynamic>();
        public IEnumerable<dynamic> LowStockProducts { get; set; } = new List<dynamic>();
    }

    public class StoreOrdersViewModel
    {
        public List<OrderViewModel> Orders { get; set; } = new List<OrderViewModel>();
        public int TotalOrders { get; set; }
        public int PendingOrders { get; set; }
        public int CompletedOrders { get; set; }
        public int CancelledOrders { get; set; }
        public decimal TotalRevenue { get; set; }
        public string StatusFilter { get; set; }
        public DateTime? DateFromFilter { get; set; }
        public DateTime? DateToFilter { get; set; }
        public int CurrentPage { get; set; } = 1;
        public int TotalPages { get; set; } = 1;
        public int PageSize { get; set; } = 10;
    }

    public class StoreProductsViewModel
    {
        public List<ProductViewModel> Products { get; set; } = new List<ProductViewModel>();
        public List<CategoryViewModel> Categories { get; set; } = new List<CategoryViewModel>();
        public int TotalProducts { get; set; }
        public int ActiveProducts { get; set; }
        public int OutOfStockProducts { get; set; }
        public int LowStockProducts { get; set; }
        public string CategoryFilter { get; set; }
        public string SearchTerm { get; set; }
        public string StatusFilter { get; set; }
        public int CurrentPage { get; set; } = 1;
        public int TotalPages { get; set; } = 1;
        public int PageSize { get; set; } = 10;
    }

    public class ProductViewModelAdmin
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public decimal Price { get; set; }
        public int StockQuantity { get; set; }
        public bool IsAvailable { get; set; }
        public string ImageUrl { get; set; }
        public string CategoryName { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class StoreAnalyticsViewModel
    {
        public decimal TotalRevenue { get; set; }
        public int TotalOrders { get; set; }
        public int TotalCustomers { get; set; }
        public decimal AverageOrderValue { get; set; }
        public List<MonthlyRevenueViewModel> MonthlyRevenue { get; set; } = new List<MonthlyRevenueViewModel>();
        public List<ProductSalesViewModel> TopProducts { get; set; } = new List<ProductSalesViewModel>();
        public List<DailyOrdersViewModel> DailyOrders { get; set; } = new List<DailyOrdersViewModel>();
        public Dictionary<string, int> OrdersByStatus { get; set; } = new Dictionary<string, int>();
    }

    public class MonthlyRevenueViewModel
    {
        public string Month { get; set; }
        public decimal Revenue { get; set; }
        public int Orders { get; set; }
    }

    public class ProductSalesViewModel
    {
        public string ProductName { get; set; }
        public int QuantitySold { get; set; }
        public decimal Revenue { get; set; }
    }

    public class DailyOrdersViewModel
    {
        public DateTime Date { get; set; }
        public int Orders { get; set; }
        public decimal Revenue { get; set; }
    }
}