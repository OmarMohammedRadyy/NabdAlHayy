using Microsoft.EntityFrameworkCore;
using NabdAlHayy.Web.Data;
using NabdAlHayy.Web.Models;

namespace NabdAlHayy.Web.Services
{
    public class StoreService : IStoreService
    {
        private readonly ApplicationDbContext _context;

        public StoreService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<Store>> GetStoresByLocationAsync(double latitude, double longitude, double radiusKm = 10)
        {
            // Use Haversine formula to calculate distance
            var stores = await _context.Stores
                .Include(s => s.Category)
                .Include(s => s.Owner)
                .Where(s => s.IsActive && s.IsVerified)
                .ToListAsync();

            return stores.Where(s => CalculateDistance(latitude, longitude, s.Latitude, s.Longitude) <= radiusKm)
                        .OrderBy(s => CalculateDistance(latitude, longitude, s.Latitude, s.Longitude))
                        .ToList();
        }

        public async Task<Store?> GetStoreByIdAsync(int storeId)
        {
            return await _context.Stores
                .Include(s => s.Category)
                .Include(s => s.Owner)
                .Include(s => s.StoreProducts)
                    .ThenInclude(sp => sp.Product)
                        .ThenInclude(p => p.Category)
                .FirstOrDefaultAsync(s => s.Id == storeId && s.IsActive);
        }

        public async Task<IEnumerable<Store>> GetStoresByCategoryAsync(int categoryId, double latitude, double longitude)
        {
            var stores = await _context.Stores
                .Include(s => s.Category)
                .Include(s => s.Owner)
                .Where(s => s.CategoryId == categoryId && s.IsActive && s.IsVerified)
                .ToListAsync();

            return stores.OrderBy(s => CalculateDistance(latitude, longitude, s.Latitude, s.Longitude))
                        .ToList();
        }

        public async Task<IEnumerable<StoreCategory>> GetStoreCategoriesAsync()
        {
            return await _context.StoreCategories
                .Where(c => c.IsActive)
                .OrderBy(c => c.SortOrder)
                .ThenBy(c => c.Name)
                .ToListAsync();
        }

        public async Task<bool> IsStoreOpenAsync(int storeId)
        {
            var store = await _context.Stores.FindAsync(storeId);
            if (store == null || !store.IsActive) return false;

            if (store.IsOpen24Hours) return true;

            var currentTime = DateTime.Now.TimeOfDay;
            return currentTime >= store.OpeningTime && currentTime <= store.ClosingTime;
        }

        public async Task<IEnumerable<Store>> SearchStoresAsync(string searchTerm, double latitude, double longitude)
        {
            var stores = await _context.Stores
                .Include(s => s.Category)
                .Include(s => s.Owner)
                .Where(s => s.IsActive && s.IsVerified &&
                           (s.Name.Contains(searchTerm) || 
                            s.Description.Contains(searchTerm) ||
                            s.Category.Name.Contains(searchTerm)))
                .ToListAsync();

            return stores.OrderBy(s => CalculateDistance(latitude, longitude, s.Latitude, s.Longitude))
                        .ToList();
        }

        private static double CalculateDistance(double lat1, double lon1, double lat2, double lon2)
        {
            // Haversine formula
            const double R = 6371; // Earth's radius in kilometers

            var dLat = ToRadians(lat2 - lat1);
            var dLon = ToRadians(lon2 - lon1);

            var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                    Math.Cos(ToRadians(lat1)) * Math.Cos(ToRadians(lat2)) *
                    Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

            var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));

            return R * c;
        }

        private static double ToRadians(double degrees)
        {
            return degrees * Math.PI / 180;
        }
    }
}