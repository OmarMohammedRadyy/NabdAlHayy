using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NabdAlHayy.Web.Data;
using NabdAlHayy.Web.Models;
using NabdAlHayy.Web.ViewModels;

namespace NabdAlHayy.Web.Areas.Admin.Controllers
{
    public class StoresController : BaseAdminController
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<StoresController> _logger;

        public StoresController(ApplicationDbContext context, ILogger<StoresController> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<IActionResult> Index(string? search, int? categoryId, bool? isActive, int page = 1, int pageSize = 20)
        {
            ViewData["Title"] = "Stores Management";
            
            var query = _context.Stores
                .Include(s => s.Category)
                .Include(s => s.Owner)
                .AsQueryable();

            // Apply filters
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(s => s.Name.Contains(search) || 
                                        s.Description.Contains(search) ||
                                        s.Owner.Email.Contains(search));
                ViewData["Search"] = search;
            }

            if (categoryId.HasValue)
            {
                query = query.Where(s => s.CategoryId == categoryId.Value);
                ViewData["CategoryId"] = categoryId.Value;
            }

            if (isActive.HasValue)
            {
                query = query.Where(s => s.IsActive == isActive.Value);
                ViewData["IsActive"] = isActive.Value;
            }

            var totalStores = await query.CountAsync();
            var stores = await query
                .OrderByDescending(s => s.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(s => new AdminStoreListViewModel
                {
                    Id = s.Id,
                    Name = s.Name,
                    Description = s.Description,
                    CategoryName = s.Category != null ? s.Category.Name : "No Category",
                    OwnerName = $"{s.Owner.FirstName} {s.Owner.LastName}",
                    OwnerEmail = s.Owner.Email,
                    IsActive = s.IsActive,
                    CreatedAt = s.CreatedAt,
                    ProductCount = _context.StoreProducts.Count(sp => sp.StoreId == s.Id),
                    OrderCount = _context.OrderItems.Count(oi => oi.StoreId == s.Id),
                    Revenue = _context.OrderItems
                        .Where(oi => oi.StoreId == s.Id && oi.Order.Status == OrderStatus.Delivered)
                        .Sum(oi => (decimal?)oi.TotalPrice) ?? 0
                })
                .ToListAsync();

            // Get categories for filter dropdown
            ViewBag.Categories = await _context.StoreCategories
                .OrderBy(c => c.Name)
                .ToListAsync();

            ViewData["Page"] = page;
            ViewData["PageSize"] = pageSize;
            ViewData["TotalPages"] = (int)Math.Ceiling((double)totalStores / pageSize);
            ViewData["TotalStores"] = totalStores;

            return View(stores);
        }

        public async Task<IActionResult> Details(int id)
        {
            ViewData["Title"] = "Store Details";
            
            var store = await _context.Stores
                .Include(s => s.Category)
                .Include(s => s.Owner)
                .Include(s => s.StoreProducts)
                    .ThenInclude(sp => sp.Product)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (store == null)
            {
                SetErrorMessage("Store not found.");
                return RedirectToAction(nameof(Index));
            }

            // Get recent orders for this store
            var recentOrders = await _context.OrderItems
                .Include(oi => oi.Order)
                    .ThenInclude(o => o.Customer)
                .Where(oi => oi.StoreId == id)
                .OrderByDescending(oi => oi.Order.OrderDate)
                .Take(10)
                .Select(oi => oi.Order)
                .Distinct()
                .ToListAsync();

            // Get store statistics
            var stats = new
            {
                TotalProducts = store.StoreProducts.Count(),
                ActiveProducts = store.StoreProducts.Count(sp => sp.IsAvailable),
                TotalOrders = await _context.OrderItems.CountAsync(oi => oi.StoreId == id),
                TotalRevenue = await _context.OrderItems
                    .Where(oi => oi.StoreId == id && oi.Order.Status == OrderStatus.Delivered)
                    .SumAsync(oi => (decimal?)oi.TotalPrice) ?? 0,
                AverageRating = 4.5, // TODO: Implement rating system
                LastOrder = recentOrders.FirstOrDefault()?.OrderDate
            };

            ViewBag.RecentOrders = recentOrders;
            ViewBag.StoreStats = stats;

            return View(store);
        }

        [HttpPost]
        public async Task<IActionResult> ToggleActive(int id)
        {
            try
            {
                var store = await _context.Stores.FindAsync(id);
                if (store == null)
                {
                    return Json(new { success = false, message = "Store not found." });
                }

                store.IsActive = !store.IsActive;
                await _context.SaveChangesAsync();

                _logger.LogInformation($"Store {store.Name} active status changed to {store.IsActive} by admin {User.Identity?.Name}");
                
                return Json(new { success = true, isActive = store.IsActive });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error toggling store active status for store ID: {id}");
                return Json(new { success = false, message = "An error occurred while updating store status." });
            }
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var store = await _context.Stores
                    .Include(s => s.StoreProducts)
                    .FirstOrDefaultAsync(s => s.Id == id);
                    
                if (store == null)
                {
                    SetErrorMessage("Store not found.");
                    return RedirectToAction(nameof(Index));
                }

                // Check if store has orders
                var hasOrders = await _context.OrderItems.AnyAsync(oi => oi.StoreId == id);
                if (hasOrders)
                {
                    SetErrorMessage("Cannot delete store with existing orders. Consider deactivating instead.");
                    return RedirectToAction(nameof(Index));
                }

                // Remove store products first
                _context.StoreProducts.RemoveRange(store.StoreProducts);
                _context.Stores.Remove(store);
                await _context.SaveChangesAsync();

                _logger.LogInformation($"Store {store.Name} deleted by admin {User.Identity?.Name}");
                SetSuccessMessage($"Store {store.Name} has been deleted successfully.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error deleting store ID: {id}");
                SetErrorMessage("An error occurred while deleting the store.");
            }

            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Products(int id, int page = 1, int pageSize = 20)
        {
            ViewData["Title"] = "Store Products";
            
            var store = await _context.Stores.FindAsync(id);
            if (store == null)
            {
                SetErrorMessage("Store not found.");
                return RedirectToAction(nameof(Index));
            }

            var query = _context.StoreProducts
                .Include(sp => sp.Product)
                .Where(sp => sp.StoreId == id);

            var totalProducts = await query.CountAsync();
            var products = await query
                .OrderBy(sp => sp.Product.Name)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewData["Store"] = store;
            ViewData["Page"] = page;
            ViewData["PageSize"] = pageSize;
            ViewData["TotalPages"] = (int)Math.Ceiling((double)totalProducts / pageSize);
            ViewData["TotalProducts"] = totalProducts;

            return View(products);
        }

        [HttpGet]
        public async Task<IActionResult> GetStoreStats()
        {
            try
            {
                var now = DateTime.Now;
                var today = now.Date;
                var thisWeek = today.AddDays(-(int)today.DayOfWeek);
                var thisMonth = new DateTime(today.Year, today.Month, 1);

                var stats = new
                {
                    TotalStores = await _context.Stores.CountAsync(),
                    ActiveStores = await _context.Stores.CountAsync(s => s.IsActive),
                    NewStoresThisMonth = await _context.Stores.CountAsync(s => s.CreatedAt >= thisMonth),
                    StoresByCategory = await _context.Stores
                        .Include(s => s.Category)
                        .GroupBy(s => s.Category != null ? s.Category.Name : "No Category")
                        .Select(g => new { Category = g.Key, Count = g.Count() })
                        .ToListAsync(),
                    TopStoresByRevenue = await _context.OrderItems
                        .Include(oi => oi.Store)
                        .Where(oi => oi.Order.Status == OrderStatus.Delivered)
                        .GroupBy(oi => new { oi.StoreId, oi.Store.Name })
                        .Select(g => new { 
                            StoreId = g.Key.StoreId,
                            StoreName = g.Key.Name, 
                            Revenue = g.Sum(oi => oi.TotalPrice) 
                        })
                        .OrderByDescending(s => s.Revenue)
                        .Take(10)
                        .ToListAsync()
                };

                return Json(stats);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting store statistics");
                return Json(new { error = "Error loading statistics" });
            }
        }

        [HttpGet]
        public async Task<IActionResult> ExportStores(string? search, int? categoryId, bool? isActive)
        {
            try
            {
                var query = _context.Stores
                    .Include(s => s.Category)
                    .Include(s => s.Owner)
                    .AsQueryable();

                // Apply same filters as Index
                if (!string.IsNullOrEmpty(search))
                {
                    query = query.Where(s => s.Name.Contains(search) || 
                                            s.Description.Contains(search) ||
                                            s.Owner.Email.Contains(search));
                }

                if (categoryId.HasValue)
                {
                    query = query.Where(s => s.CategoryId == categoryId.Value);
                }

                if (isActive.HasValue)
                {
                    query = query.Where(s => s.IsActive == isActive.Value);
                }

                var stores = await query
                    .OrderBy(s => s.Name)
                    .ToListAsync();

                // Create CSV content
                var csvContent = "Store Name,Description,Category,Owner Name,Owner Email,Status,Phone,Address,Registration Date\n";
                foreach (var store in stores)
                {
                    var categoryName = store.Category?.Name ?? "No Category";
                    var ownerName = $"{store.Owner.FirstName} {store.Owner.LastName}";
                    csvContent += $"\"{store.Name}\",\"{store.Description}\",\"{categoryName}\",\"{ownerName}\",\"{store.Owner.Email}\",\"{(store.IsActive ? "Active" : "Inactive")}\",\"{store.PhoneNumber}\",\"{store.Address}\",\"{store.CreatedAt:yyyy-MM-dd}\"\n";
                }

                var bytes = System.Text.Encoding.UTF8.GetBytes(csvContent);
                var fileName = $"stores_export_{DateTime.Now:yyyyMMdd_HHmmss}.csv";

                return File(bytes, "text/csv", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error exporting stores");
                SetErrorMessage("An error occurred while exporting stores.");
                return RedirectToAction(nameof(Index));
            }
        }
    }
}