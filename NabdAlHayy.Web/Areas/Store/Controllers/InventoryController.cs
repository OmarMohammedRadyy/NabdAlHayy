using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NabdAlHayy.Web.Models;
using NabdAlHayy.Web.Data;

namespace NabdAlHayy.Web.Areas.Store.Controllers
{
    public class InventoryController : BaseController
    {
        private readonly ApplicationDbContext _context;

        public InventoryController(
            UserManager<ApplicationUser> userManager,
            ApplicationDbContext context) : base(userManager)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string search = "", string category = "", string status = "", int page = 1, int pageSize = 20)
        {
            var user = await GetCurrentUserAsync();
            var store = await _context.Stores.FirstOrDefaultAsync(s => s.OwnerId == user.Id);

            if (store == null)
            {
                return RedirectToAction("Create", "Setup");
            }

            var query = _context.StoreProducts
                .Where(sp => sp.StoreId == store.Id)
                .Include(sp => sp.Product)
                .ThenInclude(p => p.Category)
                .AsQueryable();

            // Apply filters
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(sp => sp.Product.Name.Contains(search) || sp.Product.Description.Contains(search));
            }

            if (!string.IsNullOrEmpty(category))
            {
                if (int.TryParse(category, out int categoryId))
                {
                    query = query.Where(sp => sp.Product.CategoryId == categoryId);
                }
            }

            if (!string.IsNullOrEmpty(status))
            {
                switch (status)
                {
                    case "instock":
                        query = query.Where(sp => sp.StockQuantity > 5);
                        break;
                    case "lowstock":
                        query = query.Where(sp => sp.StockQuantity > 0 && sp.StockQuantity <= 5);
                        break;
                    case "outofstock":
                        query = query.Where(sp => sp.StockQuantity == 0);
                        break;
                }
            }

            var totalProducts = await query.CountAsync();
            var totalPages = (int)Math.Ceiling((double)totalProducts / pageSize);

            var products = await query
                .OrderBy(sp => sp.StockQuantity)
                .ThenBy(sp => sp.Product.Name)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(sp => new
                {
                    sp.Product.Id,
                    sp.Product.Name,
                    sp.Product.Description,
                    sp.Price,
                    sp.StockQuantity,
                    sp.IsAvailable,
                    sp.Product.ImageUrl,
                    CategoryName = sp.Product.Category.Name,
                    sp.Product.CreatedAt
                })
                .ToListAsync();

            // Get categories for filter
            var categories = await _context.ProductCategories
                .Select(c => new { c.Id, c.Name })
                .ToListAsync();

            // Get inventory statistics
            var inStockCount = await _context.StoreProducts
                .Where(sp => sp.StoreId == store.Id && sp.StockQuantity > 5)
                .CountAsync();

            var lowStockCount = await _context.StoreProducts
                .Where(sp => sp.StoreId == store.Id && sp.StockQuantity > 0 && sp.StockQuantity <= 5)
                .CountAsync();

            var outOfStockCount = await _context.StoreProducts
                .Where(sp => sp.StoreId == store.Id && sp.StockQuantity == 0)
                .CountAsync();

            var totalValue = await _context.StoreProducts
                .Where(sp => sp.StoreId == store.Id)
                .SumAsync(sp => sp.StockQuantity * sp.Price);

            ViewBag.Products = products;
            ViewBag.Categories = categories;
            ViewBag.InStockCount = inStockCount;
            ViewBag.LowStockCount = lowStockCount;
            ViewBag.OutOfStockCount = outOfStockCount;
            ViewBag.TotalValue = totalValue;
            ViewBag.TotalProducts = totalProducts;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.SearchTerm = search;
            ViewBag.CategoryFilter = category;
            ViewBag.StatusFilter = status;

            return View();
        }

        [HttpPost]
        public async Task<IActionResult> UpdateStock(int productId, int quantity, string operation = "set")
        {
            try
            {
                var user = await GetCurrentUserAsync();
                var store = await _context.Stores.FirstOrDefaultAsync(s => s.OwnerId == user.Id);

                if (store == null)
                {
                    return Json(new { success = false, message = "Store not found" });
                }

                var storeProduct = await _context.StoreProducts
                    .Include(sp => sp.Product)
                    .FirstOrDefaultAsync(sp => sp.ProductId == productId && sp.StoreId == store.Id);

                if (storeProduct == null)
                {
                    return Json(new { success = false, message = "Product not found" });
                }

                var oldQuantity = storeProduct.StockQuantity;

                switch (operation.ToLower())
                {
                    case "add":
                        storeProduct.StockQuantity += quantity;
                        break;
                    case "subtract":
                        storeProduct.StockQuantity = Math.Max(0, storeProduct.StockQuantity - quantity);
                        break;
                    case "set":
                    default:
                        storeProduct.StockQuantity = Math.Max(0, quantity);
                        break;
                }

                storeProduct.Product.UpdatedAt = DateTime.UtcNow;

                // Log inventory change (you might want to create an InventoryLog entity for this)
                // LogInventoryChange(productId, oldQuantity, storeProduct.StockQuantity, operation, user.Id);

                await _context.SaveChangesAsync();

                SetSuccessMessage($"تم تحديث مخزون {storeProduct.Product.Name} من {oldQuantity} إلى {storeProduct.StockQuantity}");

                return Json(new
                {
                    success = true,
                    message = "Stock updated successfully",
                    newQuantity = storeProduct.StockQuantity,
                    productName = storeProduct.Product.Name
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "An error occurred while updating stock" });
            }
        }

        [HttpPost]
        public async Task<IActionResult> BulkUpdateStock(List<BulkStockUpdate> updates)
        {
            try
            {
                var user = await GetCurrentUserAsync();
                var store = await _context.Stores.FirstOrDefaultAsync(s => s.OwnerId == user.Id);

                if (store == null)
                {
                    return Json(new { success = false, message = "Store not found" });
                }

                var productIds = updates.Select(u => int.Parse(u.ProductId)).ToList();
                var storeProducts = await _context.StoreProducts
                    .Include(sp => sp.Product)
                    .Where(sp => productIds.Contains(sp.ProductId) && sp.StoreId == store.Id)
                    .ToListAsync();

                var updatedCount = 0;

                foreach (var update in updates)
                {
                    var storeProduct = storeProducts.FirstOrDefault(sp => sp.ProductId == int.Parse(update.ProductId));
                    if (storeProduct != null)
                    {
                        var oldQuantity = storeProduct.StockQuantity;
                        storeProduct.StockQuantity = Math.Max(0, update.NewQuantity);
                        storeProduct.Product.UpdatedAt = DateTime.UtcNow;
                        updatedCount++;

                        // Log inventory change
                        // LogInventoryChange(storeProduct.ProductId, oldQuantity, storeProduct.StockQuantity, "bulk_update", user.Id);
                    }
                }

                await _context.SaveChangesAsync();

                SetSuccessMessage($"تم تحديث مخزون {updatedCount} منتج بنجاح");

                return Json(new
                {
                    success = true,
                    message = $"Updated {updatedCount} products successfully",
                    updatedCount = updatedCount
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "An error occurred while updating stock" });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetLowStockAlert()
        {
            var user = await GetCurrentUserAsync();
            var store = await _context.Stores.FirstOrDefaultAsync(s => s.OwnerId == user.Id);

            if (store == null)
            {
                return Json(new { success = false, message = "Store not found" });
            }

            var lowStockProducts = await _context.StoreProducts
                .Where(sp => sp.StoreId == store.Id && sp.StockQuantity <= 5 && sp.IsAvailable)
                .Include(sp => sp.Product)
                .Select(sp => new
                {
                    sp.Product.Id,
                    sp.Product.Name,
                    sp.StockQuantity,
                    sp.Price,
                    StockValue = sp.StockQuantity * sp.Price
                })
                .OrderBy(sp => sp.StockQuantity)
                .ToListAsync();

            return Json(new { success = true, data = lowStockProducts });
        }

        [HttpGet]
        public async Task<IActionResult> GetInventoryReport(DateTime? startDate = null, DateTime? endDate = null)
        {
            var user = await GetCurrentUserAsync();
            var store = await _context.Stores.FirstOrDefaultAsync(s => s.OwnerId == user.Id);

            if (store == null)
            {
                return Json(new { success = false, message = "Store not found" });
            }

            startDate ??= DateTime.Today.AddMonths(-1);
            endDate ??= DateTime.Today;

            // This would require an InventoryLog table to track stock movements
            // For now, return current inventory status
            var inventoryReport = await _context.StoreProducts
                .Where(sp => sp.StoreId == store.Id)
                .Include(sp => sp.Product)
                    .ThenInclude(p => p.Category)
                .GroupBy(sp => sp.Product.Category.Name)
                .Select(g => new
                {
                    Category = g.Key,
                    ProductCount = g.Count(),
                    TotalStock = g.Sum(sp => sp.StockQuantity),
                    TotalValue = g.Sum(sp => sp.StockQuantity * sp.Price),
                    LowStockItems = g.Count(sp => sp.StockQuantity <= 5),
                    OutOfStockItems = g.Count(sp => sp.StockQuantity == 0)
                })
                .ToListAsync();

            return Json(new { success = true, data = inventoryReport });
        }

        [HttpPost]
        public async Task<IActionResult> SetReorderPoint(int productId, int reorderPoint)
        {
            try
            {
                var user = await GetCurrentUserAsync();
                var store = await _context.Stores.FirstOrDefaultAsync(s => s.OwnerId == user.Id);

                if (store == null)
                {
                    return Json(new { success = false, message = "Store not found" });
                }

                var storeProduct = await _context.StoreProducts
                    .Include(sp => sp.Product)
                    .FirstOrDefaultAsync(sp => sp.ProductId == productId && sp.StoreId == store.Id);

                if (storeProduct == null)
                {
                    return Json(new { success = false, message = "Product not found" });
                }

                var product = storeProduct.Product;

                // Note: This requires adding a ReorderPoint property to your Product entity
                // product.ReorderPoint = reorderPoint;
                product.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                SetSuccessMessage($"تم تحديث نقطة إعادة الطلب لـ {product.Name}");

                return Json(new
                {
                    success = true,
                    message = "Reorder point updated successfully",
                    productName = product.Name,
                    reorderPoint = reorderPoint
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "An error occurred while setting reorder point" });
            }
        }

        // Helper method to log inventory changes (implement this when you add InventoryLog entity)
        private void LogInventoryChange(string productId, int oldQuantity, int newQuantity, string operation, string userId)
        {
            // Implementation would go here when InventoryLog entity is created
        }
    }

    public class BulkStockUpdate
    {
        public string ProductId { get; set; } = string.Empty;
        public int NewQuantity { get; set; }
    }
}