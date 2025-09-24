using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NabdAlHayy.Web.Models;
using NabdAlHayy.Web.Data;
using NabdAlHayy.Web.ViewModels;

namespace NabdAlHayy.Web.Areas.Store.Controllers
{
    public class AnalyticsController : BaseController
    {
        private readonly ApplicationDbContext _context;

        public AnalyticsController(
            UserManager<ApplicationUser> userManager,
            ApplicationDbContext context) : base(userManager)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var user = await GetCurrentUserAsync();
            var store = await _context.Stores.FirstOrDefaultAsync(s => s.OwnerId == user.Id);

            if (store == null)
            {
                return RedirectToAction("Create", "Setup");
            }

            // Calculate date ranges
            var today = DateTime.Today;
            var thisMonth = new DateTime(today.Year, today.Month, 1);
            var lastMonth = thisMonth.AddMonths(-1);
            var last12Months = thisMonth.AddMonths(-12);

            // Get total statistics
            var totalRevenue = await _context.Orders
                .Where(o => o.OrderItems.Any(oi => oi.StoreProduct.StoreId == store.Id) && o.Status == OrderStatus.Delivered)
                .SumAsync(o => o.TotalAmount);

            var totalOrders = await _context.Orders
                .Where(o => o.OrderItems.Any(oi => oi.StoreProduct.StoreId == store.Id))
                .CountAsync();

            var totalCustomers = await _context.Orders
                .Where(o => o.OrderItems.Any(oi => oi.StoreProduct.StoreId == store.Id))
                .Select(o => o.CustomerId)
                .Distinct()
                .CountAsync();

            var averageOrderValue = totalOrders > 0 ? totalRevenue / totalOrders : 0;

            // Get monthly revenue for the last 12 months
            var monthlyRevenue = await _context.Orders
                .Where(o => o.OrderItems.Any(oi => oi.StoreProduct.StoreId == store.Id) && o.OrderDate >= last12Months && o.Status == OrderStatus.Delivered)
                .GroupBy(o => new { o.OrderDate.Year, o.OrderDate.Month })
                .Select(g => new MonthlyRevenueViewModel
                {
                    Month = g.Key.Year + "-" + (g.Key.Month < 10 ? "0" + g.Key.Month : g.Key.Month.ToString()),
                    Revenue = g.Sum(o => o.TotalAmount),
                    Orders = g.Count()
                })
                .OrderBy(m => m.Month)
                .ToListAsync();

            // Get top selling products
            var topProducts = await _context.OrderItems
                .Where(oi => oi.StoreProduct.StoreId == store.Id && oi.Order.Status == OrderStatus.Delivered)
                .GroupBy(oi => new { oi.ProductId, oi.Product.Name })
                .Select(g => new ProductSalesViewModel
                {
                    ProductName = g.Key.Name,
                    QuantitySold = g.Sum(oi => oi.Quantity),
                    Revenue = g.Sum(oi => oi.Quantity * oi.UnitPrice)
                })
                .OrderByDescending(p => p.Revenue)
                .Take(10)
                .ToListAsync();

            // Get daily orders for the last 30 days
            var last30Days = today.AddDays(-30);
            var dailyOrders = await _context.Orders
                .Where(o => o.OrderItems.Any(oi => oi.StoreProduct.StoreId == store.Id) && o.OrderDate.Date >= last30Days)
                .GroupBy(o => o.OrderDate.Date)
                .Select(g => new DailyOrdersViewModel
                {
                    Date = g.Key,
                    Orders = g.Count(),
                    Revenue = g.Where(o => o.Status == OrderStatus.Delivered).Sum(o => o.TotalAmount)
                })
                .OrderBy(d => d.Date)
                .ToListAsync();

            // Get orders by status
            var ordersByStatus = await _context.Orders
                .Where(o => o.OrderItems.Any(oi => oi.StoreProduct.StoreId == store.Id))
                .GroupBy(o => o.Status)
                .ToDictionaryAsync(g => g.Key.ToString(), g => g.Count());

            var viewModel = new StoreAnalyticsViewModel
            {
                TotalRevenue = totalRevenue,
                TotalOrders = totalOrders,
                TotalCustomers = totalCustomers,
                AverageOrderValue = averageOrderValue,
                MonthlyRevenue = monthlyRevenue,
                TopProducts = topProducts,
                DailyOrders = dailyOrders,
                OrdersByStatus = ordersByStatus
            };

            return View(viewModel);
        }

        [HttpGet]
        public async Task<IActionResult> GetRevenueChart(int months = 12)
        {
            var user = await GetCurrentUserAsync();
            var store = await _context.Stores.FirstOrDefaultAsync(s => s.OwnerId == user.Id);

            if (store == null)
            {
                return Json(new { success = false, message = "Store not found" });
            }

            var startDate = DateTime.Today.AddMonths(-months);
            var monthlyData = await _context.Orders
                .Where(o => o.OrderItems.Any(oi => oi.StoreProduct.StoreId == store.Id) && o.OrderDate >= startDate && o.Status == OrderStatus.Delivered)
                .GroupBy(o => new { o.OrderDate.Year, o.OrderDate.Month })
                .Select(g => new
                {
                    Month = g.Key.Year + "-" + (g.Key.Month < 10 ? "0" + g.Key.Month : g.Key.Month.ToString()),
                    Revenue = g.Sum(o => o.TotalAmount),
                    Orders = g.Count()
                })
                .OrderBy(m => m.Month)
                .ToListAsync();

            return Json(new { success = true, data = monthlyData });
        }

        [HttpGet]
        public async Task<IActionResult> GetTopProductsChart(int count = 10)
        {
            var user = await GetCurrentUserAsync();
            var store = await _context.Stores.FirstOrDefaultAsync(s => s.OwnerId == user.Id);

            if (store == null)
            {
                return Json(new { success = false, message = "Store not found" });
            }

            var topProducts = await _context.OrderItems
                .Where(oi => oi.StoreProduct.StoreId == store.Id && oi.Order.Status == OrderStatus.Delivered)
                .GroupBy(oi => new { oi.ProductId, oi.Product.Name })
                .Select(g => new
                {
                    ProductName = g.Key.Name,
                    QuantitySold = g.Sum(oi => oi.Quantity),
                    Revenue = g.Sum(oi => oi.Quantity * oi.UnitPrice)
                })
                .OrderByDescending(p => p.QuantitySold)
                .Take(count)
                .ToListAsync();

            return Json(new { success = true, data = topProducts });
        }

        [HttpGet]
        public async Task<IActionResult> GetOrdersStatusChart()
        {
            var user = await GetCurrentUserAsync();
            var store = await _context.Stores.FirstOrDefaultAsync(s => s.OwnerId == user.Id);

            if (store == null)
            {
                return Json(new { success = false, message = "Store not found" });
            }

            var statusData = await _context.Orders
                .Where(o => o.OrderItems.Any(oi => oi.StoreProduct.StoreId == store.Id))
                .GroupBy(o => o.Status)
                .Select(g => new
                {
                    Status = GetStatusText(g.Key),
                    Count = g.Count()
                })
                .ToListAsync();

            return Json(new { success = true, data = statusData });
        }

        [HttpGet]
        public async Task<IActionResult> GetCustomerAnalytics()
        {
            var user = await GetCurrentUserAsync();
            var store = await _context.Stores.FirstOrDefaultAsync(s => s.OwnerId == user.Id);

            if (store == null)
            {
                return Json(new { success = false, message = "Store not found" });
            }

            var customerAnalytics = await _context.Orders
                .Where(o => o.OrderItems.Any(oi => oi.StoreProduct.StoreId == store.Id) && o.Status == OrderStatus.Delivered)
                .GroupBy(o => new { o.CustomerId, CustomerName = o.Customer.FirstName + " " + o.Customer.LastName })
                .Select(g => new
                {
                    CustomerName = g.Key.CustomerName,
                    OrderCount = g.Count(),
                    TotalSpent = g.Sum(o => o.TotalAmount),
                    AverageOrderValue = g.Average(o => o.TotalAmount)
                })
                .OrderByDescending(c => c.TotalSpent)
                .Take(10)
                .ToListAsync();

            return Json(new { success = true, data = customerAnalytics });
        }

        [HttpGet]
        public async Task<IActionResult> GetPerformanceMetrics(DateTime? startDate = null, DateTime? endDate = null)
        {
            var user = await GetCurrentUserAsync();
            var store = await _context.Stores.FirstOrDefaultAsync(s => s.OwnerId == user.Id);

            if (store == null)
            {
                return Json(new { success = false, message = "Store not found" });
            }

            startDate ??= DateTime.Today.AddMonths(-1);
            endDate ??= DateTime.Today;

            var orders = await _context.Orders
                .Where(o => o.OrderItems.Any(oi => oi.StoreProduct.StoreId == store.Id) && o.OrderDate.Date >= startDate && o.OrderDate.Date <= endDate)
                .ToListAsync();

            var completedOrders = orders.Where(o => o.Status == OrderStatus.Delivered).ToList();
            var cancelledOrders = orders.Where(o => o.Status == OrderStatus.Cancelled).ToList();

            var metrics = new
            {
                TotalOrders = orders.Count,
                CompletedOrders = completedOrders.Count,
                CancelledOrders = cancelledOrders.Count,
                CompletionRate = orders.Count > 0 ? (double)completedOrders.Count / orders.Count * 100 : 0,
                CancellationRate = orders.Count > 0 ? (double)cancelledOrders.Count / orders.Count * 100 : 0,
                TotalRevenue = completedOrders.Sum(o => o.TotalAmount),
                AverageOrderValue = completedOrders.Count > 0 ? completedOrders.Average(o => o.TotalAmount) : 0,
                AveragePreparationTime = GetAveragePreparationTime(completedOrders)
            };

            return Json(new { success = true, data = metrics });
        }

        private double GetAveragePreparationTime(List<Order> orders)
        {
            var preparationTimes = new List<double>();

            foreach (var order in orders)
            {
                // Calculate preparation time based on order timestamps
                // This would require tracking when order was confirmed and when it was ready
                // For now, return store's standard preparation time
            }

            return preparationTimes.Count > 0 ? preparationTimes.Average() : 0;
        }

        private string GetStatusText(OrderStatus status)
        {
            return status switch
            {
                OrderStatus.Pending => "في الانتظار",
                OrderStatus.Confirmed => "مؤكد",
                OrderStatus.Preparing => "قيد التحضير",
                OrderStatus.ReadyForPickup => "جاهز للاستلام",
                OrderStatus.OutForDelivery => "في الطريق",
                OrderStatus.Delivered => "تم التسليم",
                OrderStatus.Cancelled => "ملغي",
                _ => "غير معروف"
            };
        }
    }
}