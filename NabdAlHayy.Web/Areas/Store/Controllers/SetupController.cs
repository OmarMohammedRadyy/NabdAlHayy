using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using NabdAlHayy.Web.Data;
using NabdAlHayy.Web.Models;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace NabdAlHayy.Web.Areas.Store.Controllers
{
    [Area("Store")]
    [Authorize(Roles = "StoreOwner")]
    public class SetupController : BaseController
    {
        private readonly ApplicationDbContext _context;

        public SetupController(ApplicationDbContext context, UserManager<ApplicationUser> userManager) : base(userManager)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            try
            {
                var user = await GetCurrentUserAsync();

                // لا تستخدم ?. داخل تعبير LINQ: خزّن القيمة أولًا
                var ownerId = user?.Id ?? string.Empty;

                // التحقق: هل لدى المستخدم متجر سابق؟
                var existingStoreCount = await _context.Stores
                    .Where(s => s.OwnerId == ownerId)
                    .CountAsync();

                if (existingStoreCount > 0)
                {
                    return RedirectToAction("Index", "Home", new { area = "Store" });
                }

                // تحميل الفئات عبر LINQ (آمن حتى لو كانت القائمة فارغة)
                var categories = await _context.StoreCategories
                    .Where(c => c.IsActive == true)
                    .Select(c => new { c.Id, c.Name })
                    .OrderBy(c => c.Name)
                    .ToListAsync();

                // Debug
                if (categories == null)
                {
                    System.Diagnostics.Debug.WriteLine("Categories is null");
                }
                else if (categories.Count == 0)
                {
                    System.Diagnostics.Debug.WriteLine("Categories is empty");
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine($"Categories count: {categories.Count}");
                    var first = categories.FirstOrDefault();
                    if (first != null)
                        System.Diagnostics.Debug.WriteLine($"First category - Id: {first.Id}, Name: {first.Name}");
                }

                ViewBag.Categories = categories;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Exception in Create GET: {ex.Message}");
                // فئات افتراضية عند فشل القراءة
                ViewBag.Categories = new[]
                {
                    new { Id = 1, Name = "مطاعم" },
                    new { Id = 2, Name = "بقالة" },
                    new { Id = 3, Name = "صيدليات" },
                    new { Id = 4, Name = "مخابز" },
                    new { Id = 5, Name = "مشروبات" },
                    new { Id = 6, Name = "إلكترونيات" }
                };
            }

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Models.Store store, IFormFile? logoFile)
        {
            try
            {
                var user = await GetCurrentUserAsync();

                // تعبئة المعرّف المملوك من الخادم وإزالة أخطاء التحقق للحقول التي لا تأتي من الفورم
                store.OwnerId = user?.Id ?? string.Empty;

                // إزالة مفاتيح من ModelState تمنع الإرسال بسبب خصائص ملاحيّة Required لا تُرسل من النموذج
                ModelState.Remove(nameof(Models.Store.OwnerId));
                ModelState.Remove(nameof(Models.Store.Owner));
                ModelState.Remove(nameof(Models.Store.Category));
                // في حال وجود ظل/خاصية أخرى ناتجة عن المخطط:
                ModelState.Remove("Category1");

                if (user == null)
                {
                    ModelState.AddModelError("", "يجب تسجيل الدخول أولاً");
                }

                if (string.IsNullOrWhiteSpace(store.Name))
                    ModelState.AddModelError("Name", "يجب إدخال اسم المتجر");

                if (string.IsNullOrWhiteSpace(store.PhoneNumber))
                    ModelState.AddModelError("PhoneNumber", "يجب إدخال رقم الهاتف");

                if (string.IsNullOrWhiteSpace(store.Address))
                    ModelState.AddModelError("Address", "يجب إدخال عنوان المتجر");

                if (store.CategoryId <= 0)
                    ModelState.AddModelError("CategoryId", "يجب اختيار فئة المتجر");

                // Debug: Log model state errors
                foreach (var key in ModelState.Keys)
                {
                    var state = ModelState[key];
                    if (state.Errors.Count > 0)
                    {
                        foreach (var error in state.Errors)
                        {
                            System.Diagnostics.Debug.WriteLine($"ModelState Error - Key: {key}, Error: {error.ErrorMessage}");
                        }
                    }
                }

                if (ModelState.IsValid && user != null)
                {
                    var sql = @"
                        INSERT INTO Stores (
                            Name, Description, Address, PhoneNumber, Email, 
                            CategoryId, CategoryId1, OwnerId, Latitude, Longitude, 
                            OpeningTime, ClosingTime, DeliveryRadius, 
                            MinimumOrderAmount, DeliveryFee, PreparationTime,
                            IsActive, IsVerified, CreatedAt, UpdatedAt,
                            LogoUrl, WorkingHours, ImageUrl, EstimatedDeliveryTimeMinutes, IsOpen24Hours
                        ) VALUES (
                            @Name, @Description, @Address, @PhoneNumber, @Email,
                            @CategoryId, @CategoryId1, @OwnerId, @Latitude, @Longitude,
                            @OpeningTime, @ClosingTime, @DeliveryRadius,
                            @MinimumOrderAmount, @DeliveryFee, @PreparationTime,
                            @IsActive, @IsVerified, @CreatedAt, @UpdatedAt,
                            @LogoUrl, @WorkingHours, @ImageUrl, @EstimatedDeliveryTimeMinutes, @IsOpen24Hours
                        )";

                    var parameters = new[]
                    {
                        new Microsoft.Data.SqlClient.SqlParameter("@Name", store.Name?.Trim() ?? ""),
                        new Microsoft.Data.SqlClient.SqlParameter("@Description", store.Description?.Trim() ?? ""),
                        new Microsoft.Data.SqlClient.SqlParameter("@Address", store.Address?.Trim() ?? ""),
                        new Microsoft.Data.SqlClient.SqlParameter("@PhoneNumber", store.PhoneNumber?.Trim() ?? ""),
                        new Microsoft.Data.SqlClient.SqlParameter("@Email", string.IsNullOrWhiteSpace(store.Email) ? user.Email : store.Email.Trim()),
                        new Microsoft.Data.SqlClient.SqlParameter("@CategoryId", store.CategoryId),
                        new Microsoft.Data.SqlClient.SqlParameter("@CategoryId1", store.CategoryId), // Shadow property
                        new Microsoft.Data.SqlClient.SqlParameter("@OwnerId", store.OwnerId),
                        new Microsoft.Data.SqlClient.SqlParameter("@Latitude", store.Latitude != 0 ? store.Latitude : 24.7136),
                        new Microsoft.Data.SqlClient.SqlParameter("@Longitude", store.Longitude != 0 ? store.Longitude : 46.6753),
                        new Microsoft.Data.SqlClient.SqlParameter("@OpeningTime", store.OpeningTime != TimeSpan.Zero ? store.OpeningTime : new TimeSpan(9, 0, 0)),
                        new Microsoft.Data.SqlClient.SqlParameter("@ClosingTime", store.ClosingTime != TimeSpan.Zero ? store.ClosingTime : new TimeSpan(22, 0, 0)),
                        new Microsoft.Data.SqlClient.SqlParameter("@DeliveryRadius", store.DeliveryRadius > 0 ? store.DeliveryRadius : 5.0),
                        new Microsoft.Data.SqlClient.SqlParameter("@MinimumOrderAmount", store.MinimumOrderAmount > 0 ? store.MinimumOrderAmount : 25.0m),
                        new Microsoft.Data.SqlClient.SqlParameter("@DeliveryFee", store.DeliveryFee >= 0 ? store.DeliveryFee : 10.0m),
                        new Microsoft.Data.SqlClient.SqlParameter("@PreparationTime", store.PreparationTime > 0 ? store.PreparationTime : 30),
                        new Microsoft.Data.SqlClient.SqlParameter("@IsActive", false),
                        new Microsoft.Data.SqlClient.SqlParameter("@IsVerified", false),
                        new Microsoft.Data.SqlClient.SqlParameter("@CreatedAt", DateTime.UtcNow),
                        new Microsoft.Data.SqlClient.SqlParameter("@UpdatedAt", DateTime.UtcNow),
                        new Microsoft.Data.SqlClient.SqlParameter("@LogoUrl", "/images/stores/default-logo.png"),
                        new Microsoft.Data.SqlClient.SqlParameter("@WorkingHours", "9:00 AM - 10:00 PM"),
                        new Microsoft.Data.SqlClient.SqlParameter("@ImageUrl", "/images/stores/default-image.png"),
                        new Microsoft.Data.SqlClient.SqlParameter("@EstimatedDeliveryTimeMinutes", 30),
                        new Microsoft.Data.SqlClient.SqlParameter("@IsOpen24Hours", false)
                    };

                    await _context.Database.ExecuteSqlRawAsync(sql, parameters);

                    TempData["SuccessMessage"] = "تم تسجيل متجرك بنجاح! سيتم مراجعته من قبل الإدارة وتفعيله قريباً";
                    return RedirectToAction("Index", "Home", new { area = "Store" });
                }
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", $"حدث خطأ أثناء تسجيل المتجر: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Exception in Create POST: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Exception StackTrace: {ex.StackTrace}");
            }

            // إعادة تحميل الفئات للقائمة المنسدلة (LINQ آمن)
            var categories = await _context.StoreCategories
                .Where(c => c.IsActive == true)
                .Select(c => new { c.Id, c.Name })
                .OrderBy(c => c.Name)
                .ToListAsync();

            // Debug
            if (categories == null)
            {
                System.Diagnostics.Debug.WriteLine("Categories is null in POST method");
            }
            else if (categories.Count == 0)
            {
                System.Diagnostics.Debug.WriteLine("Categories is empty in POST method");
            }
            else
            {
                System.Diagnostics.Debug.WriteLine($"Categories count in POST: {categories.Count}");
            }

            ViewBag.Categories = categories;

            return View(store);
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var user = await GetCurrentUserAsync();
            var ownerId = user?.Id ?? string.Empty;

            var store = await _context.Stores
                .Include(s => s.Category)
                .FirstOrDefaultAsync(s => s.OwnerId == ownerId);

            if (store == null)
            {
                return RedirectToAction("Create");
            }

            return View(store);
        }

        [HttpGet]
        public async Task<IActionResult> Edit()
        {
            var user = await GetCurrentUserAsync();
            var ownerId = user?.Id ?? string.Empty;

            var store = await _context.Stores
                .FirstOrDefaultAsync(s => s.OwnerId == ownerId);

            if (store == null)
            {
                return RedirectToAction("Create");
            }

            ViewBag.Categories = await _context.StoreCategories
                .Where(c => c.IsActive == true)
                .Select(c => new { c.Id, c.Name })
                .OrderBy(c => c.Name)
                .ToListAsync();

            return View(store);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Models.Store store, IFormFile? logoFile)
        {
            try
            {
                var user = await GetCurrentUserAsync();
                var ownerId = user?.Id ?? string.Empty;

                var existingStore = await _context.Stores
                    .FirstOrDefaultAsync(s => s.OwnerId == ownerId);

                if (existingStore == null)
                {
                    return RedirectToAction("Create");
                }

                if (ModelState.IsValid)
                {
                    existingStore.Name = store.Name;
                    existingStore.Description = store.Description;
                    existingStore.Address = store.Address;
                    existingStore.PhoneNumber = store.PhoneNumber;
                    existingStore.Email = store.Email;
                    existingStore.CategoryId = store.CategoryId;
                    existingStore.Latitude = store.Latitude;
                    existingStore.Longitude = store.Longitude;
                    existingStore.OpeningTime = store.OpeningTime;
                    existingStore.ClosingTime = store.ClosingTime;
                    existingStore.DeliveryRadius = store.DeliveryRadius;
                    existingStore.MinimumOrderAmount = store.MinimumOrderAmount;
                    existingStore.DeliveryFee = store.DeliveryFee;
                    existingStore.PreparationTime = store.PreparationTime;
                    existingStore.UpdatedAt = DateTime.UtcNow;

                    if (logoFile != null && logoFile.Length > 0)
                    {
                        // existingStore.LogoUrl = await SaveLogoFile(logoFile);
                    }

                    await _context.SaveChangesAsync();

                    SetSuccessMessage("تم تحديث معلومات المتجر بنجاح");
                    return RedirectToAction("Index");
                }
            }
            catch
            {
                SetErrorMessage("حدث خطأ أثناء تحديث معلومات المتجر");
            }

            ViewBag.Categories = await _context.StoreCategories
                .Where(c => c.IsActive == true)
                .Select(c => new { c.Id, c.Name })
                .OrderBy(c => c.Name)
                .ToListAsync();

            return View(store);
        }
    }
}
