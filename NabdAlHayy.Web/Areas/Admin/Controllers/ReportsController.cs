using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NabdAlHayy.Web.Data;
using NabdAlHayy.Web.Models;
using NabdAlHayy.Web.ViewModels;

namespace NabdAlHayy.Web.Areas.Admin.Controllers
{
    public class ReportsController : BaseAdminController
    {
        private readonly ApplicationDbContext _context;

        public ReportsController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            // Get basic statistics
            var totalOrders = await _context.Orders.CountAsync();
            var totalRevenue = await _context.Orders
                .Where(o => o.Status == OrderStatus.Delivered)
                .SumAsync(o => (decimal?)o.TotalAmount) ?? 0;
            
            var totalUsers = await _context.Users.CountAsync();
            var totalStores = await _context.Stores.CountAsync();
            var totalProducts = await _context.Products.CountAsync();

            ViewBag.TotalOrders = totalOrders;
            ViewBag.TotalRevenue = totalRevenue;
            ViewBag.TotalUsers = totalUsers;
            ViewBag.TotalStores = totalStores;
            ViewBag.TotalProducts = totalProducts;

            return View();
        }

        [HttpGet]
        public async Task<IActionResult> SalesReport(DateTime? startDate = null, DateTime? endDate = null)
        {
            startDate ??= DateTime.Today.AddDays(-30);
            endDate ??= DateTime.Today;

            var salesData = await _context.Orders
                .Where(o => o.OrderDate >= startDate && o.OrderDate <= endDate && o.Status == OrderStatus.Delivered)
                .GroupBy(o => o.OrderDate.Date)
                .Select(g => new
                {
                    Date = g.Key,
                    OrderCount = g.Count(),
                    Revenue = g.Sum(o => o.TotalAmount)
                })
                .OrderBy(x => x.Date)
                .ToListAsync();

            return Json(new { success = true, data = salesData });
        }

        [HttpGet]
        public async Task<IActionResult> TopStores(int limit = 10)
        {
            var topStores = await _context.Stores
                .Include(s => s.Owner)
                .Select(s => new
                {
                    s.Id,
                    s.Name,
                    OwnerName = s.Owner != null ? $"{s.Owner.FirstName} {s.Owner.LastName}" : "غير معروف",
                    OrderCount = s.Orders.Count,
                    Revenue = s.Orders.Where(o => o.Status == OrderStatus.Delivered).Sum(o => o.TotalAmount)
                })
                .OrderByDescending(s => s.Revenue)
                .Take(limit)
                .ToListAsync();

            return Json(new { success = true, data = topStores });
        }

        [HttpGet]
        public async Task<IActionResult> TopProducts(int limit = 10)
        {
            var topProducts = await _context.Products
                .Select(p => new
                {
                    p.Id,
                    p.Name,
                    Category = p.Category != null ? p.Category.Name : "غير مصنف",
                    OrderCount = p.OrderItems.Sum(oi => oi.Quantity),
                    Revenue = p.OrderItems.Where(oi => oi.Order.Status == OrderStatus.Delivered).Sum(oi => oi.Quantity * oi.UnitPrice)
                })
                .OrderByDescending(p => p.Revenue)
                .Take(limit)
                .ToListAsync();

            return Json(new { success = true, data = topProducts });
        }

        [HttpGet]
        public async Task<IActionResult> UserGrowthReport()
        {
            var userGrowth = await _context.Users
                .GroupBy(u => u.CreatedAt.Date)
                .Select(g => new
                {
                    Date = g.Key,
                    UserCount = g.Count()
                })
                .OrderBy(x => x.Date)
                .ToListAsync();

            return Json(new { success = true, data = userGrowth });
        }

        [HttpGet]
        public async Task<IActionResult> ExportSalesReport(DateTime? startDate = null, DateTime? endDate = null)
        {
            startDate ??= DateTime.Today.AddDays(-30);
            endDate ??= DateTime.Today;

            var salesData = await _context.Orders
                .Where(o => o.OrderDate >= startDate && o.OrderDate <= endDate && o.Status == OrderStatus.Delivered)
                .Include(o => o.Customer)
                .Select(o => new
                {
                    o.OrderNumber,
                    CustomerName = $"{o.Customer.FirstName} {o.Customer.LastName}",
                    o.TotalAmount,
                    o.OrderDate,
                    o.PaymentStatus
                })
                .OrderBy(o => o.OrderDate)
                .ToListAsync();

            // Create CSV content
            var csvContent = "رقم الطلب,اسم العميل,المبلغ,التاريخ,حالة الدفع\n";
            foreach (var sale in salesData)
            {
                csvContent += $"\"{sale.OrderNumber}\",\"{sale.CustomerName}\",\"{sale.TotalAmount}\",\"{sale.OrderDate:yyyy-MM-dd}\",\"{sale.PaymentStatus}\"\n";
            }

            var bytes = System.Text.Encoding.UTF8.GetBytes(csvContent);
            var fileName = $"sales_report_{DateTime.Now:yyyyMMdd_HHmmss}.csv";

            return File(bytes, "text/csv", fileName);
        }
    }
}