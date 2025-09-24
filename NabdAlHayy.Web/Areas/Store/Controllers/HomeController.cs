using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NabdAlHayy.Web.Models;
using NabdAlHayy.Web.Data;
using NabdAlHayy.Web.ViewModels;

namespace NabdAlHayy.Web.Areas.Store.Controllers
{
    public class HomeController : BaseController
    {
        private readonly ApplicationDbContext _context;

        public HomeController(
            UserManager<ApplicationUser> userManager,
            ApplicationDbContext context) : base(userManager)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var user = await GetCurrentUserAsync();
            if (user == null)
            {
                return RedirectToAction("Login", "Account", new { area = "" });
            }

            // Get the store owned by the current user
            var store = await _context.Stores
                .Include(s => s.Category)
                .FirstOrDefaultAsync(s => s.OwnerId == user.Id);

            if (store == null)
            {
                // Store not found, redirect to store creation
                return RedirectToAction("Create", "Setup");
            }

            // Get statistics for the dashboard
            var today = DateTime.Today;
            var thisMonth = new DateTime(today.Year, today.Month, 1);
            var lastMonth = thisMonth.AddMonths(-1);

            // Orders statistics
            var todayOrders = await _context.Orders
                .Where(o => o.OrderItems.Any(oi => oi.StoreId == store.Id) && o.OrderDate.Date == today)
                .CountAsync();

            var thisMonthOrders = await _context.Orders
                .Where(o => o.OrderItems.Any(oi => oi.StoreId == store.Id) && o.OrderDate >= thisMonth)
                .CountAsync();

            var lastMonthOrders = await _context.Orders
                .Where(o => o.OrderItems.Any(oi => oi.StoreId == store.Id) && o.OrderDate >= lastMonth && o.OrderDate < thisMonth)
                .CountAsync();

            // Revenue statistics
            var todayRevenue = await _context.Orders
                .Where(o => o.OrderItems.Any(oi => oi.StoreId == store.Id) && o.OrderDate.Date == today && o.Status == OrderStatus.Delivered)
                .SumAsync(o => o.TotalAmount);

            var thisMonthRevenue = await _context.Orders
                .Where(o => o.OrderItems.Any(oi => oi.StoreId == store.Id) && o.OrderDate >= thisMonth && o.Status == OrderStatus.Delivered)
                .SumAsync(o => o.TotalAmount);

            var lastMonthRevenue = await _context.Orders
                .Where(o => o.OrderItems.Any(oi => oi.StoreId == store.Id) && o.OrderDate >= lastMonth && o.OrderDate < thisMonth && o.Status == OrderStatus.Delivered)
                .SumAsync(o => o.TotalAmount);

            // Products statistics
            var totalProducts = await _context.StoreProducts
                .Where(sp => sp.StoreId == store.Id)
                .CountAsync();

            var activeProducts = await _context.StoreProducts
                .Where(sp => sp.StoreId == store.Id && sp.IsAvailable)
                .CountAsync();

            // Pending orders
            var pendingOrders = await _context.Orders
                .Where(o => o.OrderItems.Any(oi => oi.StoreId == store.Id) && 
                           (o.Status == OrderStatus.Pending || 
                            o.Status == OrderStatus.Confirmed || 
                            o.Status == OrderStatus.Preparing))
                .CountAsync();

            // Recent orders
            var recentOrders = await _context.Orders
                .Where(o => o.OrderItems.Any(oi => oi.StoreId == store.Id))
                .Include(o => o.Customer)
                .OrderByDescending(o => o.OrderDate)
                .Take(10)
                .Select(o => new
                {
                    o.Id,
                    o.OrderNumber,
                    CustomerName = o.Customer.FirstName + " " + o.Customer.LastName,
                    o.TotalAmount,
                    o.Status,
                    CreatedAt = o.OrderDate
                })
                .ToListAsync();

            // Low stock products
            var lowStockProducts = await _context.StoreProducts
                .Where(sp => sp.StoreId == store.Id && sp.StockQuantity <= 5 && sp.IsAvailable)
                .Include(sp => sp.Product)
                .Select(sp => new
                {
                    sp.Product.Id,
                    sp.Product.Name,
                    sp.StockQuantity,
                    sp.Price
                })
                .ToListAsync();

            var viewModel = new StoreDashboardViewModel
            {
                Store = store,
                TodayOrders = todayOrders,
                ThisMonthOrders = thisMonthOrders,
                OrdersGrowth = lastMonthOrders > 0 ? ((double)(thisMonthOrders - lastMonthOrders) / lastMonthOrders * 100) : 0,
                TodayRevenue = todayRevenue,
                ThisMonthRevenue = thisMonthRevenue,
                RevenueGrowth = lastMonthRevenue > 0 ? (double)(thisMonthRevenue - lastMonthRevenue) / (double)lastMonthRevenue * 100 : 0,
                TotalProducts = totalProducts,
                ActiveProducts = activeProducts,
                PendingOrders = pendingOrders,
                RecentOrders = recentOrders,
                LowStockProducts = lowStockProducts
            };

            return View(viewModel);
        }

        [HttpGet]
        public async Task<IActionResult> GetOrdersChart(int days = 30)
        {
            var user = await GetCurrentUserAsync();
            var store = await _context.Stores.FirstOrDefaultAsync(s => s.OwnerId == user.Id);
            
            if (store == null)
            {
                return Json(new { success = false, message = "Store not found" });
            }

            var startDate = DateTime.Today.AddDays(-days);
            var orders = await _context.Orders
                .Where(o => o.OrderItems.Any(oi => oi.StoreId == store.Id) && o.OrderDate >= startDate)
                .GroupBy(o => o.OrderDate.Date)
                .Select(g => new
                {
                    Date = g.Key,
                    Count = g.Count(),
                    Revenue = g.Where(o => o.Status == OrderStatus.Delivered).Sum(o => o.TotalAmount)
                })
                .OrderBy(x => x.Date)
                .ToListAsync();

            // Convert dates to string format after retrieving from database
            var formattedOrders = orders.Select(o => new
            {
                Date = o.Date.ToString("yyyy-MM-dd"),
                Count = o.Count,
                Revenue = o.Revenue
            }).ToList();

            return Json(new
            {
                success = true,
                data = formattedOrders
            });
        }

        [HttpGet]
        public async Task<IActionResult> GetOrderStatusChart()
        {
            var user = await GetCurrentUserAsync();
            var store = await _context.Stores.FirstOrDefaultAsync(s => s.OwnerId == user.Id);
            
            if (store == null)
            {
                return Json(new { success = false, message = "Store not found" });
            }

            var statusCounts = await _context.Orders
                .Where(o => o.OrderItems.Any(oi => oi.StoreId == store.Id))
                .GroupBy(o => o.Status)
                .Select(g => new
                {
                    Status = g.Key.ToString(),
                    Count = g.Count()
                })
                .ToListAsync();

            return Json(new
            {
                success = true,
                data = statusCounts
            });
        }
    }
}