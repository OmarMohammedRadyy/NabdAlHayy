using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NabdAlHayy.Web.Data;
using NabdAlHayy.Web.Models;
using NabdAlHayy.Web.ViewModels;

namespace NabdAlHayy.Web.Areas.Admin.Controllers
{
    public class ProductsController : BaseAdminController
    {
        private readonly ApplicationDbContext _context;

        public ProductsController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string search = "", int categoryId = 0, int page = 1, int pageSize = 20)
        {
            var query = _context.Products
                .Include(p => p.Category)
                .AsQueryable();

            // Apply filters
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(p => p.Name.Contains(search) || p.Description.Contains(search));
            }

            if (categoryId > 0)
            {
                query = query.Where(p => p.CategoryId == categoryId);
            }

            var totalProducts = await query.CountAsync();
            var products = await query
                .OrderBy(p => p.Name)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(p => new AdminProductListViewModel
                {
                    Id = p.Id,
                    Name = p.Name,
                    Description = p.Description,
                    CategoryName = p.Category != null ? p.Category.Name : "غير مصنف",
                    Brand = p.Brand ?? "",
                    ImageUrl = p.ImageUrl ?? "",
                    IsActive = p.IsActive,
                    CreatedAt = p.CreatedAt,
                    StoreCount = p.StoreProducts.Count,
                    MinPrice = p.StoreProducts.Any() ? p.StoreProducts.Min(sp => sp.Price) : 0,
                    MaxPrice = p.StoreProducts.Any() ? p.StoreProducts.Max(sp => sp.Price) : 0,
                    TotalStock = p.StoreProducts.Sum(sp => sp.StockQuantity)
                })
                .ToListAsync();

            var categories = await _context.ProductCategories
                .Select(c => new CategoryViewModel
                {
                    Id = c.Id.ToString(),
                    Name = c.Name
                })
                .ToListAsync();

            var viewModel = new StoreProductsViewModel
            {
                Products = products.Select(p => new ProductViewModel
                {
                    Id = p.Id,
                    StoreProductId = 0, // This is for store-specific products, not general products
                    Name = p.Name,
                    NameArabic = p.Name, // Using Name for both since we don't have NameArabic in AdminProductListViewModel
                    Description = p.Description,
                    ImageUrl = p.ImageUrl,
                    Brand = p.Brand ?? "",
                    Price = p.MinPrice, // Using min price as default
                    DiscountedPrice = null, // No discount info in AdminProductListViewModel
                    Unit = "قطعة", // Default unit
                    UnitSize = 1, // Default unit size
                    StockQuantity = (int)p.TotalStock,
                    IsAvailable = p.IsActive,
                    IsFeatured = false, // No featured info in AdminProductListViewModel
                    StoreName = "", // No store info in AdminProductListViewModel
                    StoreId = 0, // No store info in AdminProductListViewModel
                    StoreDistance = 0, // No distance info in AdminProductListViewModel
                    CategoryName = p.CategoryName,
                    CreatedAt = p.CreatedAt
                }).ToList(),
                Categories = categories,
                TotalProducts = totalProducts,
                ActiveProducts = products.Count(p => p.IsActive),
                OutOfStockProducts = products.Count(p => p.TotalStock == 0),
                LowStockProducts = products.Count(p => p.TotalStock > 0 && p.TotalStock <= 5),
                CategoryFilter = categoryId.ToString(),
                SearchTerm = search,
                CurrentPage = page,
                TotalPages = (int)Math.Ceiling((double)totalProducts / pageSize),
                PageSize = pageSize
            };

            return View(viewModel);
        }

        [HttpPost]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                return Json(new { success = false, message = "المنتج غير موجود" });
            }

            product.IsActive = !product.IsActive;
            product.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            var status = product.IsActive ? "مفعل" : "معطل";
            return Json(new { success = true, message = $"تم {status} المنتج بنجاح" });
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var product = await _context.Products
                .Include(p => p.StoreProducts)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product == null)
            {
                return Json(new { success = false, message = "المنتج غير موجود" });
            }

            // Check if product is used in any orders
            var hasOrders = await _context.OrderItems.AnyAsync(oi => oi.ProductId == id);
            if (hasOrders)
            {
                return Json(new { success = false, message = "لا يمكن حذف المنتج لأنه مستخدم في طلبات" });
            }

            // Remove store products first
            _context.StoreProducts.RemoveRange(product.StoreProducts);
            
            // Remove the product
            _context.Products.Remove(product);
            
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "تم حذف المنتج بنجاح" });
        }
    }
}