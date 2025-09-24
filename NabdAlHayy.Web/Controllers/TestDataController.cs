using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NabdAlHayy.Web.Data;
using Microsoft.AspNetCore.Identity;
using NabdAlHayy.Web.Models;

namespace NabdAlHayy.Web.Controllers
{
    public class TestDataController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public TestDataController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> CreateSampleStores()
        {
            try
            {
                // First, ensure we have store categories
                var categoriesCount = await _context.Database
                    .SqlQueryRaw<int>("SELECT COUNT(*) as Value FROM StoreCategories")
                    .FirstOrDefaultAsync();

                if (categoriesCount == 0)
                {
                    // Create store categories using raw SQL
                    var categorySql = @"
                        INSERT INTO StoreCategories (Name, NameArabic, Description, IconUrl, ColorCode, IsActive, SortOrder, CreatedAt)
                        VALUES 
                        ('Restaurants', 'مطاعم', 'مطاعم ومأكولات متنوعة', '/images/categories/restaurant.png', '#ff6b6b', 1, 1, GETUTCDATE()),
                        ('Groceries', 'بقالة', 'مواد غذائية وأساسيات المنزل', '/images/categories/grocery.png', '#4ecdc4', 1, 2, GETUTCDATE()),
                        ('Pharmacies', 'صيدليات', 'صيدليات وأدوية', '/images/categories/pharmacy.png', '#45b7d1', 1, 3, GETUTCDATE()),
                        ('Bakeries', 'مخابز', 'مخابز وحلويات', '/images/categories/bakery.png', '#f39c12', 1, 4, GETUTCDATE()),
                        ('Beverages', 'مشروبات', 'مشروبات ساخنة وباردة', '/images/categories/beverages.png', '#e74c3c', 1, 5, GETUTCDATE()),
                        ('Electronics', 'إلكترونيات', 'أجهزة إلكترونية وملحقات', '/images/categories/electronics.png', '#9b59b6', 1, 6, GETUTCDATE())";

                    await _context.Database.ExecuteSqlRawAsync(categorySql);
                }

                // Get some store owners
                var storeOwners = await _userManager.GetUsersInRoleAsync("StoreOwner");
                
                if (!storeOwners.Any())
                {
                    return Json(new { success = false, message = "No store owners found. Please create store owner accounts first." });
                }

                // Check if stores already exist
                var storesCount = await _context.Database
                    .SqlQueryRaw<int>("SELECT COUNT(*) as Value FROM Stores")
                    .FirstOrDefaultAsync();

                if (storesCount > 0)
                {
                    return Json(new { success = true, message = $"Database already has {storesCount} stores." });
                }

                // Create sample stores using raw SQL
                var storesSql = @"
                    INSERT INTO Stores (
                        Name, Description, Address, PhoneNumber, Email, CategoryId, CategoryId1, OwnerId, 
                        Latitude, Longitude, OpeningTime, ClosingTime, DeliveryRadius, 
                        MinimumOrderAmount, DeliveryFee, PreparationTime, IsActive, IsVerified,
                        CreatedAt, UpdatedAt, LogoUrl, WorkingHours, ImageUrl, EstimatedDeliveryTimeMinutes, IsOpen24Hours
                    ) VALUES ";

                var storeValues = new List<string>();
                
                // Create 3 sample stores
                var sampleStores = new[]
                {
                    new {
                        Name = "مطعم الأصالة",
                        Description = "مأكولات عربية أصيلة وشعبية",
                        Address = "الرياض، حي العليا، شارع الملك فهد",
                        PhoneNumber = "0112345678",
                        Email = "info@asala-restaurant.com",
                        CategoryId = 1, // Restaurants
                        OwnerId = storeOwners.First().Id,
                        Latitude = 24.6877,
                        Longitude = 46.7219
                    },
                    new {
                        Name = "بقالة النور",
                        Description = "جميع احتياجاتك اليومية متوفرة لدينا",
                        Address = "الرياض، حي الملز، شارع الأمير عبدالله",
                        PhoneNumber = "0112345679",
                        Email = "info@noor-grocery.com",
                        CategoryId = 2, // Groceries
                        OwnerId = storeOwners.Skip(1).FirstOrDefault()?.Id ?? storeOwners.First().Id,
                        Latitude = 24.6408,
                        Longitude = 46.7728
                    },
                    new {
                        Name = "صيدلية الشفاء",
                        Description = "صيدلية متكاملة وأدوية عالية الجودة",
                        Address = "الرياض، حي الروضة، طريق الملك خالد",
                        PhoneNumber = "0112345680",
                        Email = "info@shifa-pharmacy.com",
                        CategoryId = 3, // Pharmacies
                        OwnerId = storeOwners.Skip(2).FirstOrDefault()?.Id ?? storeOwners.First().Id,
                        Latitude = 24.7136,
                        Longitude = 46.6753
                    }
                };

                for (int i = 0; i < sampleStores.Length; i++)
                {
                    var store = sampleStores[i];
                    storeValues.Add($@"(
                        N'{store.Name}', N'{store.Description}', N'{store.Address}',
                        '{store.PhoneNumber}', '{store.Email}', {store.CategoryId}, {store.CategoryId}, '{store.OwnerId}',
                        {store.Latitude}, {store.Longitude}, '09:00:00', '22:00:00', 5.0,
                        25.0, 10.0, 30, 1, 1,
                        GETUTCDATE(), GETUTCDATE(), '/images/stores/default-logo.png',
                        '9:00 AM - 10:00 PM', '/images/stores/default-image.png', 30, 0
                    )");
                }

                var fullStoresSql = storesSql + string.Join(",", storeValues);
                await _context.Database.ExecuteSqlRawAsync(fullStoresSql);

                return Json(new { success = true, message = "Successfully created 3 sample stores!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Error: {ex.Message}" });
            }
        }
    }
}