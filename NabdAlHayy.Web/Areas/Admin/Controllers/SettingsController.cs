using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NabdAlHayy.Web.Data;
using NabdAlHayy.Web.Models;

namespace NabdAlHayy.Web.Areas.Admin.Controllers
{
    public class SettingsController : BaseAdminController
    {
        private readonly ApplicationDbContext _context;

        public SettingsController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            // Get system settings
            var settings = await _context.SystemSettings.FirstOrDefaultAsync();
            if (settings == null)
            {
                settings = new SystemSetting
                {
                    SiteName = "Nabd Al-Hayy",
                    SiteDescription = "منصة التوصيل المحلي",
                    SupportEmail = "support@nabdalhayy.com",
                    SupportPhone = "+966XXXXXXXXX",
                    Currency = "ريال",
                    DeliveryFee = 10.00m,
                    MinimumOrderAmount = 20.00m,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };
                
                _context.SystemSettings.Add(settings);
                await _context.SaveChangesAsync();
            }

            return View(settings);
        }

        [HttpPost]
        public async Task<IActionResult> UpdateSettings(SystemSetting model)
        {
            var settings = await _context.SystemSettings.FirstOrDefaultAsync();
            if (settings == null)
            {
                settings = new SystemSetting
                {
                    CreatedAt = DateTime.UtcNow
                };
                _context.SystemSettings.Add(settings);
            }

            settings.SiteName = model.SiteName;
            settings.SiteDescription = model.SiteDescription;
            settings.SupportEmail = model.SupportEmail;
            settings.SupportPhone = model.SupportPhone;
            settings.Currency = model.Currency;
            settings.DeliveryFee = model.DeliveryFee;
            settings.MinimumOrderAmount = model.MinimumOrderAmount;
            settings.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            SetSuccessMessage("تم تحديث الإعدادات بنجاح");
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> ToggleMaintenanceMode()
        {
            var settings = await _context.SystemSettings.FirstOrDefaultAsync();
            if (settings != null)
            {
                settings.IsMaintenanceMode = !settings.IsMaintenanceMode;
                settings.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();

                var mode = settings.IsMaintenanceMode ? "الصيانة" : "التشغيل العادي";
                return Json(new { success = true, message = $"تم تفعيل وضع {mode}" });
            }

            return Json(new { success = false, message = "حدث خطأ في تحديث الإعدادات" });
        }

        [HttpGet]
        public async Task<IActionResult> GetAppInfo()
        {
            var settings = await _context.SystemSettings.FirstOrDefaultAsync();
            var appInfo = new
            {
                Version = "1.0.0",
                Environment = "Development",
                Database = "SQL Server",
                SiteName = settings?.SiteName ?? "Nabd Al-Hayy",
                UsersCount = await _context.Users.CountAsync(),
                StoresCount = await _context.Stores.CountAsync(),
                OrdersCount = await _context.Orders.CountAsync()
            };

            return Json(appInfo);
        }
    }
}