using Microsoft.EntityFrameworkCore;
using NabdAlHayy.Web.Data;
using NabdAlHayy.Web.Models;

namespace NabdAlHayy.Web.Services
{
    public class ProductService : IProductService
    {
        private readonly ApplicationDbContext _context;

        public ProductService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<StoreProduct>> GetProductsByStoreAsync(int storeId)
        {
            return await _context.StoreProducts
                .Include(sp => sp.Product)
                    .ThenInclude(p => p.Category)
                .Include(sp => sp.Store)
                .Where(sp => sp.StoreId == storeId && sp.IsAvailable && sp.StockQuantity > 0)
                .OrderBy(sp => sp.Product.Name)
                .ToListAsync();
        }

        public async Task<IEnumerable<StoreProduct>> GetProductsByCategoryAsync(int categoryId, double latitude, double longitude)
        {
            var storeProducts = await _context.StoreProducts
                .Include(sp => sp.Product)
                    .ThenInclude(p => p.Category)
                .Include(sp => sp.Store)
                .Where(sp => sp.Product.CategoryId == categoryId && 
                           sp.IsAvailable && 
                           sp.StockQuantity > 0 &&
                           sp.Store.IsActive)
                .ToListAsync();

            // Filter by location and sort by distance
            return storeProducts
                .Where(sp => CalculateDistance(latitude, longitude, sp.Store.Latitude, sp.Store.Longitude) <= 10)
                .OrderBy(sp => CalculateDistance(latitude, longitude, sp.Store.Latitude, sp.Store.Longitude))
                .ToList();
        }

        public async Task<StoreProduct?> GetStoreProductByIdAsync(int storeProductId)
        {
            return await _context.StoreProducts
                .Include(sp => sp.Product)
                    .ThenInclude(p => p.Category)
                .Include(sp => sp.Store)
                    .ThenInclude(s => s.Category)
                .FirstOrDefaultAsync(sp => sp.Id == storeProductId);
        }

        public async Task<IEnumerable<ProductCategory>> GetProductCategoriesAsync()
        {
            return await _context.ProductCategories
                .Where(c => c.IsActive)
                .OrderBy(c => c.SortOrder)
                .ThenBy(c => c.Name)
                .ToListAsync();
        }

        public async Task<IEnumerable<StoreProduct>> SearchProductsAsync(string searchTerm, double latitude, double longitude)
        {
            var storeProducts = await _context.StoreProducts
                .Include(sp => sp.Product)
                    .ThenInclude(p => p.Category)
                .Include(sp => sp.Store)
                .Where(sp => sp.IsAvailable && 
                           sp.StockQuantity > 0 &&
                           sp.Store.IsActive &&
                           (sp.Product.Name.Contains(searchTerm) ||
                            sp.Product.NameArabic.Contains(searchTerm) ||
                            sp.Product.Description.Contains(searchTerm) ||
                            sp.Product.Brand.Contains(searchTerm)))
                .ToListAsync();

            return storeProducts
                .Where(sp => CalculateDistance(latitude, longitude, sp.Store.Latitude, sp.Store.Longitude) <= 10)
                .OrderBy(sp => CalculateDistance(latitude, longitude, sp.Store.Latitude, sp.Store.Longitude))
                .ToList();
        }

        public async Task<IEnumerable<StoreProduct>> GetFeaturedProductsAsync(double latitude, double longitude)
        {
            var storeProducts = await _context.StoreProducts
                .Include(sp => sp.Product)
                    .ThenInclude(p => p.Category)
                .Include(sp => sp.Store)
                .Where(sp => sp.IsFeatured && 
                           sp.IsAvailable && 
                           sp.StockQuantity > 0 &&
                           sp.Store.IsActive)
                .ToListAsync();

            return storeProducts
                .Where(sp => CalculateDistance(latitude, longitude, sp.Store.Latitude, sp.Store.Longitude) <= 10)
                .OrderBy(sp => CalculateDistance(latitude, longitude, sp.Store.Latitude, sp.Store.Longitude))
                .Take(20)
                .ToList();
        }

        public async Task<IEnumerable<StoreProduct>> GetPopularProductsAsync(double latitude, double longitude)
        {
            // Get products based on order frequency (simplified - you might want to add more complex logic)
            var popularProductIds = await _context.OrderItems
                .GroupBy(oi => oi.ProductId)
                .OrderByDescending(g => g.Count())
                .Take(50)
                .Select(g => g.Key)
                .ToListAsync();

            var storeProducts = await _context.StoreProducts
                .Include(sp => sp.Product)
                    .ThenInclude(p => p.Category)
                .Include(sp => sp.Store)
                .Where(sp => popularProductIds.Contains(sp.ProductId) &&
                           sp.IsAvailable && 
                           sp.StockQuantity > 0 &&
                           sp.Store.IsActive)
                .ToListAsync();

            return storeProducts
                .Where(sp => CalculateDistance(latitude, longitude, sp.Store.Latitude, sp.Store.Longitude) <= 10)
                .OrderBy(sp => CalculateDistance(latitude, longitude, sp.Store.Latitude, sp.Store.Longitude))
                .Take(20)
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