using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NabdAlHayy.Web.Data;
using NabdAlHayy.Web.Models;
using NabdAlHayy.Web.ViewModels;

namespace NabdAlHayy.Web.Areas.Admin.Controllers
{
    public class CategoriesController : BaseAdminController
    {
        private readonly ApplicationDbContext _context;

        public CategoriesController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var productCategories = await _context.ProductCategories
                .Select(c => new CategoryViewModel
                {
                    Id = c.Id.ToString(),
                    Name = c.Name
                })
                .ToListAsync();

            var storeCategories = await _context.StoreCategories
                .Select(c => new CategoryViewModel
                {
                    Id = c.Id.ToString(),
                    Name = c.Name
                })
                .ToListAsync();

            ViewBag.ProductCategories = productCategories;
            ViewBag.StoreCategories = storeCategories;

            return View();
        }

        [HttpPost]
        public async Task<IActionResult> CreateProductCategory(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return Json(new { success = false, message = "اسم الفئة مطلوب" });
            }

            var category = new ProductCategory
            {
                Name = name,
                NameArabic = name,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.ProductCategories.Add(category);
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "تم إضافة الفئة بنجاح", id = category.Id, name = category.Name });
        }

        [HttpPost]
        public async Task<IActionResult> CreateStoreCategory(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return Json(new { success = false, message = "اسم الفئة مطلوب" });
            }

            var category = new StoreCategory
            {
                Name = name,
                NameArabic = name,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.StoreCategories.Add(category);
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "تم إضافة الفئة بنجاح", id = category.Id, name = category.Name });
        }

        [HttpPost]
        public async Task<IActionResult> DeleteProductCategory(int id)
        {
            var category = await _context.ProductCategories.FindAsync(id);
            if (category == null)
            {
                return Json(new { success = false, message = "الفئة غير موجودة" });
            }

            // Check if category is used by any products
            var hasProducts = await _context.Products.AnyAsync(p => p.CategoryId == id);
            if (hasProducts)
            {
                return Json(new { success = false, message = "لا يمكن حذف الفئة لأنها مستخدمة في منتجات" });
            }

            _context.ProductCategories.Remove(category);
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "تم حذف الفئة بنجاح" });
        }

        [HttpPost]
        public async Task<IActionResult> DeleteStoreCategory(int id)
        {
            var category = await _context.StoreCategories.FindAsync(id);
            if (category == null)
            {
                return Json(new { success = false, message = "الفئة غير موجودة" });
            }

            // Check if category is used by any stores
            var hasStores = await _context.Stores.AnyAsync(s => s.CategoryId == id);
            if (hasStores)
            {
                return Json(new { success = false, message = "لا يمكن حذف الفئة لأنها مستخدمة في متاجر" });
            }

            _context.StoreCategories.Remove(category);
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "تم حذف الفئة بنجاح" });
        }
    }
}