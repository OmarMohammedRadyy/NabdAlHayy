using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NabdAlHayy.Web.Models;
using NabdAlHayy.Web.Data;
using NabdAlHayy.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;

namespace NabdAlHayy.Web.Areas.Store.Controllers
{
    [Area("Store")]
    [Authorize(Roles = "StoreOwner")]
    public class ProductsController : BaseController
    {
        private readonly ApplicationDbContext _context;

        public ProductsController(
            UserManager<ApplicationUser> userManager,
            ApplicationDbContext context) : base(userManager)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string category = "", string search = "", string status = "", int page = 1, int pageSize = 12)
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

            if (!string.IsNullOrEmpty(category) && int.TryParse(category, out int categoryIdFilter))
            {
                query = query.Where(sp => sp.Product.CategoryId == categoryIdFilter);
            }

            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(sp => sp.Product.Name.Contains(search) || sp.Product.Description.Contains(search));
            }

            if (!string.IsNullOrEmpty(status))
            {
                if (status == "available")
                    query = query.Where(sp => sp.IsAvailable);
                else if (status == "unavailable")
                    query = query.Where(sp => !sp.IsAvailable);
                else if (status == "lowstock")
                    query = query.Where(sp => sp.StockQuantity <= 5);
            }

            var totalProducts = await query.CountAsync();
            var totalPages = (int)Math.Ceiling((double)totalProducts / pageSize);

            var products = await query
                .OrderBy(sp => sp.Product.Name)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(sp => new ProductViewModel
                {
                    Id = sp.Product.Id,
                    StoreProductId = sp.Id,
                    Name = sp.Product.Name,
                    Description = sp.Product.Description,
                    Price = sp.Price,
                    StockQuantity = sp.StockQuantity,
                    IsAvailable = sp.IsAvailable,
                    ImageUrl = sp.Product.ImageUrl,
                    CategoryName = sp.Product.Category != null ? sp.Product.Category.Name : "",
                    CreatedAt = sp.Product.CreatedAt
                })
                .ToListAsync();

            var categories = await _context.ProductCategories
                .Select(c => new CategoryViewModel
                {
                    Id = c.Id.ToString(),
                    Name = c.Name
                })
                .ToListAsync();

            var activeProducts = await _context.StoreProducts
                .Where(sp => sp.StoreId == store.Id && sp.IsAvailable)
                .CountAsync();

            var outOfStockProducts = await _context.StoreProducts
                .Where(sp => sp.StoreId == store.Id && sp.StockQuantity == 0)
                .CountAsync();

            var lowStockProducts = await _context.StoreProducts
                .Where(sp => sp.StoreId == store.Id && sp.StockQuantity > 0 && sp.StockQuantity <= 5)
                .CountAsync();

            var viewModel = new StoreProductsViewModel
            {
                Products = products,
                Categories = categories,
                TotalProducts = totalProducts,
                ActiveProducts = activeProducts,
                OutOfStockProducts = outOfStockProducts,
                LowStockProducts = lowStockProducts,
                CategoryFilter = category,
                SearchTerm = search,
                StatusFilter = status,
                CurrentPage = page,
                TotalPages = totalPages,
                PageSize = pageSize
            };

            return View(viewModel);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var user = await GetCurrentUserAsync();
            var store = await _context.Stores.FirstOrDefaultAsync(s => s.OwnerId == user.Id);

            if (store == null)
            {
                return RedirectToAction("Create", "Setup");
            }

            var categories = await _context.ProductCategories
                .Select(c => new CategoryViewModel
                {
                    Id = c.Id.ToString(),
                    Name = c.Name
                })
                .ToListAsync();

            ViewBag.Categories = categories;

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Product product, IFormFile? imageFile)
        {
            try
            {
                var user = await GetCurrentUserAsync();
                var store = await _context.Stores.FirstOrDefaultAsync(s => s.OwnerId == user.Id);

                if (store == null)
                {
                    return RedirectToAction("Create", "Setup");
                }

                if (Request.HasFormContentType && Request.Form.ContainsKey("CategoryId"))
                {
                    var categoryIdStr = Request.Form["CategoryId"].ToString();
                    if (!string.IsNullOrWhiteSpace(categoryIdStr) && int.TryParse(categoryIdStr, out int categoryId))
                    {
                        product.CategoryId = categoryId;
                    }
                    else
                    {
                        ModelState.AddModelError("CategoryId", "Please select a valid category");
                    }
                }

                // تعبئة الحقول العربية افتراضيًا إن لم تُرسل، ثم إزالة أخطاءها من ModelState
                if (string.IsNullOrWhiteSpace(product.NameArabic)) { product.NameArabic = product.Name; if (ModelState.ContainsKey("NameArabic")) ModelState.Remove("NameArabic"); }
                if (string.IsNullOrWhiteSpace(product.DescriptionArabic)) { product.DescriptionArabic = product.Description; if (ModelState.ContainsKey("DescriptionArabic")) ModelState.Remove("DescriptionArabic"); }

                // إزالة خصائص نضبطها على الخادم حتى لا تُفشل ModelState
                foreach (var key in new[] { "Id", "ImageUrl", "IsActive", "CreatedAt", "UpdatedAt", "Category", "StoreProducts" })
                {
                    if (ModelState.ContainsKey(key)) ModelState.Remove(key);
                }

                if (ModelState.IsValid)
                {
                    var newProduct = new Product
                    {
                        Name = product.Name,
                        NameArabic = product.NameArabic,
                        Description = product.Description,
                        DescriptionArabic = product.DescriptionArabic,
                        CategoryId = product.CategoryId,
                        ImageUrl = "/images/products/placeholder.jpg",
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    };

                    if (imageFile != null && imageFile.Length > 0)
                    {
                        // إبقاء المنطق كما هو (placeholder)
                        newProduct.ImageUrl = "/images/products/placeholder.jpg";
                    }

                    _context.Products.Add(newProduct);
                    await _context.SaveChangesAsync();

                    // قراءة Price/Stock/Availability بأمان كما هو منطقك
                    decimal price = 0m; int stock = 0;
                    if (Request.HasFormContentType)
                    {
                        var priceRaw = Request.Form["Price"].ToString();
                        if (!string.IsNullOrWhiteSpace(priceRaw))
                        {
                            if (!decimal.TryParse(priceRaw, NumberStyles.Number, CultureInfo.InvariantCulture, out price))
                                decimal.TryParse(priceRaw, NumberStyles.Number, CultureInfo.CurrentCulture, out price);
                        }

                        var stockRaw = Request.Form["StockQuantity"].ToString();
                        if (!string.IsNullOrWhiteSpace(stockRaw))
                            int.TryParse(stockRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out stock);
                    }

                    var storeProduct = new StoreProduct
                    {
                        ProductId = newProduct.Id,
                        StoreId = store.Id,
                        Price = price,
                        StockQuantity = stock,
                        IsAvailable = Request.HasFormContentType &&
                                      Request.Form.ContainsKey("IsAvailable") &&
                                      Request.Form["IsAvailable"].ToString().Contains("true")
                    };

                    _context.StoreProducts.Add(storeProduct);
                    await _context.SaveChangesAsync();

                    SetSuccessMessage("تم إضافة المنتج بنجاح");
                    return RedirectToAction(nameof(Index));
                }
            }
            catch (Exception ex)
            {
                SetErrorMessage("حدث خطأ أثناء إضافة المنتج: " + ex.Message);
            }

            // إعادة تحميل الفئات عند إعادة العرض
            var categories = await _context.ProductCategories
                .Select(c => new CategoryViewModel
                {
                    Id = c.Id.ToString(),
                    Name = c.Name
                })
                .ToListAsync();
            ViewBag.Categories = categories;

            return View(product);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var user = await GetCurrentUserAsync();
            var store = await _context.Stores.FirstOrDefaultAsync(s => s.OwnerId == user.Id);

            if (store == null)
            {
                return RedirectToAction("Create", "Setup");
            }

            var storeProduct = await _context.StoreProducts
                .Include(sp => sp.Product)
                .FirstOrDefaultAsync(sp => sp.ProductId == id && sp.StoreId == store.Id);

            if (storeProduct == null)
            {
                return NotFound();
            }

            var productViewModel = new Product
            {
                Id = storeProduct.Product.Id,
                Name = storeProduct.Product.Name,
                Description = storeProduct.Product.Description,
                CategoryId = storeProduct.Product.CategoryId,
                ImageUrl = storeProduct.Product.ImageUrl
            };

            ViewBag.Price = storeProduct.Price;
            ViewBag.StockQuantity = storeProduct.StockQuantity;
            ViewBag.IsAvailable = storeProduct.IsAvailable;

            ViewBag.Categories = await _context.ProductCategories
                .Select(c => new CategoryViewModel { Id = c.Id.ToString(), Name = c.Name })
                .ToListAsync();

            return View(productViewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Product product, IFormFile? imageFile)
        {
            if (id != product.Id)
            {
                return NotFound();
            }

            try
            {
                var user = await GetCurrentUserAsync();
                var store = await _context.Stores.FirstOrDefaultAsync(s => s.OwnerId == user.Id);

                if (store == null)
                {
                    return RedirectToAction("Create", "Setup");
                }

                var existingStoreProduct = await _context.StoreProducts
                    .Include(sp => sp.Product)
                    .FirstOrDefaultAsync(sp => sp.ProductId == id && sp.StoreId == store.Id);

                if (existingStoreProduct == null)
                {
                    return NotFound();
                }

                if (Request.HasFormContentType && Request.Form.ContainsKey("CategoryId") && !string.IsNullOrWhiteSpace(Request.Form["CategoryId"]))
                {
                    if (int.TryParse(Request.Form["CategoryId"], out int catId))
                        product.CategoryId = catId;
                }

                // نفس تنظيف ModelState للخصائص المضبوطة على الخادم/الافتراضية
                if (string.IsNullOrWhiteSpace(product.NameArabic)) { product.NameArabic = product.Name; if (ModelState.ContainsKey("NameArabic")) ModelState.Remove("NameArabic"); }
                if (string.IsNullOrWhiteSpace(product.DescriptionArabic)) { product.DescriptionArabic = product.Description; if (ModelState.ContainsKey("DescriptionArabic")) ModelState.Remove("DescriptionArabic"); }
                foreach (var key in new[] { "Id", "ImageUrl", "IsActive", "CreatedAt", "UpdatedAt", "Category", "StoreProducts" })
                {
                    if (ModelState.ContainsKey(key)) ModelState.Remove(key);
                }

                if (ModelState.IsValid)
                {
                    existingStoreProduct.Product.Name = product.Name;
                    existingStoreProduct.Product.NameArabic = product.NameArabic;
                    existingStoreProduct.Product.Description = product.Description;
                    existingStoreProduct.Product.DescriptionArabic = product.DescriptionArabic;
                    existingStoreProduct.Product.CategoryId = product.CategoryId;
                    existingStoreProduct.Product.UpdatedAt = DateTime.UtcNow;

                    if (imageFile != null && imageFile.Length > 0)
                    {
                        // إبقاء المنطق كما هو
                    }

                    if (Request.HasFormContentType)
                    {
                        var priceRaw = Request.Form["Price"].ToString();
                        if (!string.IsNullOrWhiteSpace(priceRaw) &&
                            (decimal.TryParse(priceRaw, NumberStyles.Number, CultureInfo.InvariantCulture, out var p) ||
                             decimal.TryParse(priceRaw, NumberStyles.Number, CultureInfo.CurrentCulture, out p)))
                        {
                            existingStoreProduct.Price = p;
                        }

                        var stockRaw = Request.Form["StockQuantity"].ToString();
                        if (!string.IsNullOrWhiteSpace(stockRaw) &&
                            int.TryParse(stockRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var q))
                        {
                            existingStoreProduct.StockQuantity = q;
                        }

                        existingStoreProduct.IsAvailable =
                            Request.Form.ContainsKey("IsAvailable") &&
                            Request.Form["IsAvailable"].ToString().Contains("true");
                    }

                    await _context.SaveChangesAsync();

                    SetSuccessMessage("تم تحديث المنتج بنجاح");
                    return RedirectToAction(nameof(Index));
                }
            }
            catch
            {
                SetErrorMessage("حدث خطأ أثناء تحديث المنتج");
            }

            ViewBag.Categories = await _context.ProductCategories
                .Select(c => new CategoryViewModel { Id = c.Id.ToString(), Name = c.Name })
                .ToListAsync();

            return View(product);
        }

        [HttpPost]
        public async Task<JsonResult> Delete(int id)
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
                    .FirstOrDefaultAsync(sp => sp.ProductId == id && sp.StoreId == store.Id);

                if (storeProduct == null)
                {
                    return Json(new { success = false, message = "Product not found" });
                }

                var hasOrders = await _context.OrderItems.AnyAsync(oi => oi.ProductId == id);
                if (hasOrders)
                {
                    return Json(new { success = false, message = "Cannot delete product as it has associated orders" });
                }

                _context.StoreProducts.Remove(storeProduct);

                var otherStoreProducts = await _context.StoreProducts.AnyAsync(sp => sp.ProductId == id && sp.StoreId != store.Id);
                if (!otherStoreProducts)
                {
                    _context.Products.Remove(storeProduct.Product);
                }

                await _context.SaveChangesAsync();

                SetSuccessMessage("تم حذف المنتج بنجاح");
                return Json(new { success = true, message = "Product deleted successfully" });
            }
            catch
            {
                return Json(new { success = false, message = "An error occurred while deleting product" });
            }
        }

        [HttpPost]
        public async Task<JsonResult> ToggleAvailability(int id)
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
                    .FirstOrDefaultAsync(sp => sp.ProductId == id && sp.StoreId == store.Id);

                if (storeProduct == null)
                {
                    return Json(new { success = false, message = "Product not found" });
                }

                storeProduct.IsAvailable = !storeProduct.IsAvailable;
                storeProduct.Product.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                var status = storeProduct.IsAvailable ? "متوفر" : "غير متوفر";
                SetSuccessMessage($"تم تحديث حالة المنتج إلى {status}");

                return Json(new { success = true, message = "Product availability updated", isAvailable = storeProduct.IsAvailable });
            }
            catch
            {
                return Json(new { success = false, message = "An error occurred while updating product availability" });
            }
        }

        [HttpPost]
        public async Task<JsonResult> UpdateStock(int id, int quantity)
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
                    .FirstOrDefaultAsync(sp => sp.ProductId == id && sp.StoreId == store.Id);

                if (storeProduct == null)
                {
                    return Json(new { success = false, message = "Product not found" });
                }

                if (quantity < 0)
                {
                    return Json(new { success = false, message = "Stock quantity cannot be negative" });
                }

                storeProduct.StockQuantity = quantity;
                storeProduct.Product.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                SetSuccessMessage("تم تحديث كمية المخزون بنجاح");

                return Json(new { success = true, message = "Stock quantity updated", stockQuantity = storeProduct.StockQuantity });
            }
            catch
            {
                return Json(new { success = false, message = "An error occurred while updating stock quantity" });
            }
        }
    }
}
