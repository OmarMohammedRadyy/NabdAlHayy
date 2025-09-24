using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NabdAlHayy.Web.Data;
using NabdAlHayy.Web.ViewModels;
using NabdAlHayy.Web.Models;

namespace NabdAlHayy.Web.Areas.Admin.Controllers
{
    public class HomeController : BaseAdminController
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<HomeController> _logger;

        public HomeController(ApplicationDbContext context, ILogger<HomeController> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<IActionResult> Index()
        {
            var dashboardData = new AdminDashboardViewModel();

            try
            {
                // Get current date for filtering
                var today = DateTime.Today;
                var thisMonth = new DateTime(today.Year, today.Month, 1);
                var lastMonth = thisMonth.AddMonths(-1);

                // Order statistics
                dashboardData.TotalOrders = await _context.Orders.CountAsync();
                dashboardData.TodayOrders = await _context.Orders
                    .CountAsync(o => o.OrderDate.Date == today);
                dashboardData.ThisMonthOrders = await _context.Orders
                    .CountAsync(o => o.OrderDate >= thisMonth);
                dashboardData.PendingOrders = await _context.Orders
                    .CountAsync(o => o.Status == OrderStatus.Pending);

                // Revenue statistics
                dashboardData.TotalRevenue = await _context.Orders
                    .Where(o => o.Status == OrderStatus.Delivered)
                    .SumAsync(o => (decimal?)o.TotalAmount) ?? 0;
                dashboardData.TodayRevenue = await _context.Orders
                    .Where(o => o.OrderDate.Date == today && o.Status == OrderStatus.Delivered)
                    .SumAsync(o => (decimal?)o.TotalAmount) ?? 0;
                dashboardData.ThisMonthRevenue = await _context.Orders
                    .Where(o => o.OrderDate >= thisMonth && o.Status == OrderStatus.Delivered)
                    .SumAsync(o => (decimal?)o.TotalAmount) ?? 0;

                // User statistics
                dashboardData.TotalUsers = await _context.Users.CountAsync();
                dashboardData.TodayRegistrations = await _context.Users
                    .CountAsync(u => u.CreatedAt.Date == today);
                dashboardData.ActiveStores = await _context.Stores
                    .CountAsync(s => s.IsActive);
                dashboardData.ActiveDrivers = await _context.Users
                    .CountAsync(u => u.UserType == UserType.Driver && u.IsActive);

                // Recent orders for dashboard
                dashboardData.RecentOrders = await _context.Orders
                    .Include(o => o.Customer)
                    .Include(o => o.OrderItems)
                        .ThenInclude(oi => oi.Store)
                    .OrderByDescending(o => o.OrderDate)
                    .Take(10)
                    .Select(o => new AdminOrderSummaryViewModel
                    {
                        Id = o.Id,
                        OrderNumber = o.OrderNumber,
                        CustomerName = $"{o.Customer.FirstName} {o.Customer.LastName}",
                        CustomerEmail = o.Customer.Email,
                        TotalAmount = o.TotalAmount,
                        Status = o.Status,
                        OrderDate = o.OrderDate,
                        StoreCount = o.OrderItems.Select(oi => oi.StoreId).Distinct().Count()
                    })
                    .ToListAsync();

                // Top performing stores
                dashboardData.TopStores = await _context.OrderItems
                    .Include(oi => oi.Store)
                    .Where(oi => oi.Order.OrderDate >= thisMonth)
                    .GroupBy(oi => new { oi.StoreId, oi.Store.Name })
                    .Select(g => new AdminStoreSummaryViewModel
                    {
                        Id = g.Key.StoreId,
                        Name = g.Key.Name,
                        OrderCount = g.Count(),
                        Revenue = g.Sum(oi => oi.TotalPrice)
                    })
                    .OrderByDescending(s => s.Revenue)
                    .Take(5)
                    .ToListAsync();

                // Order status distribution
                dashboardData.OrderStatusDistribution = await _context.Orders
                    .Where(o => o.OrderDate >= thisMonth)
                    .GroupBy(o => o.Status)
                    .Select(g => new AdminStatusDistributionViewModel
                    {
                        Status = g.Key.ToString(),
                        Count = g.Count(),
                        Percentage = 0 // Will be calculated in view
                    })
                    .ToListAsync();

                // Calculate percentages
                var totalThisMonth = dashboardData.OrderStatusDistribution.Sum(s => s.Count);
                if (totalThisMonth > 0)
                {
                    foreach (var status in dashboardData.OrderStatusDistribution)
                    {
                        status.Percentage = (status.Count * 100.0) / totalThisMonth;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading admin dashboard data");
                SetErrorMessage("Error loading dashboard data. Please try again.");
                
                // Return empty dashboard with error
                dashboardData = new AdminDashboardViewModel();
            }

            return View(dashboardData);
        }

        [HttpGet]
        public async Task<IActionResult> OrdersChart(string period = "week")
        {
            try
            {
                var data = new List<dynamic>();
                var now = DateTime.Now;

                switch (period.ToLower())
                {
                    case "week":
                        for (int i = 6; i >= 0; i--)
                        {
                            var date = now.AddDays(-i).Date;
                            var orders = await _context.Orders
                                .CountAsync(o => o.OrderDate.Date == date);
                            var revenue = await _context.Orders
                                .Where(o => o.OrderDate.Date == date && o.Status == OrderStatus.Delivered)
                                .SumAsync(o => (decimal?)o.TotalAmount) ?? 0;
                            
                            data.Add(new { 
                                date = date.ToString("MM/dd"), 
                                orders = orders, 
                                revenue = revenue 
                            });
                        }
                        break;

                    case "month":
                        for (int i = 29; i >= 0; i--)
                        {
                            var date = now.AddDays(-i).Date;
                            var orders = await _context.Orders
                                .CountAsync(o => o.OrderDate.Date == date);
                            var revenue = await _context.Orders
                                .Where(o => o.OrderDate.Date == date && o.Status == OrderStatus.Delivered)
                                .SumAsync(o => (decimal?)o.TotalAmount) ?? 0;
                            
                            data.Add(new { 
                                date = date.ToString("MM/dd"), 
                                orders = orders, 
                                revenue = revenue 
                            });
                        }
                        break;

                    case "year":
                        for (int i = 11; i >= 0; i--)
                        {
                            var startDate = new DateTime(now.Year, now.Month, 1).AddMonths(-i);
                            var endDate = startDate.AddMonths(1);
                            var orders = await _context.Orders
                                .CountAsync(o => o.OrderDate >= startDate && o.OrderDate < endDate);
                            var revenue = await _context.Orders
                                .Where(o => o.OrderDate >= startDate && o.OrderDate < endDate && o.Status == OrderStatus.Delivered)
                                .SumAsync(o => (decimal?)o.TotalAmount) ?? 0;
                            
                            data.Add(new { 
                                date = startDate.ToString("MMM yyyy"), 
                                orders = orders, 
                                revenue = revenue 
                            });
                        }
                        break;
                }

                return Json(data);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error loading orders chart data for period: {period}");
                return Json(new { error = "Error loading chart data" });
            }
        }
    }
}