using NabdAlHayy.Web.Models;

namespace NabdAlHayy.Web.Services
{
    public interface IProductService
    {
        Task<IEnumerable<StoreProduct>> GetProductsByStoreAsync(int storeId);
        Task<IEnumerable<StoreProduct>> GetProductsByCategoryAsync(int categoryId, double latitude, double longitude);
        Task<StoreProduct?> GetStoreProductByIdAsync(int storeProductId);
        Task<IEnumerable<ProductCategory>> GetProductCategoriesAsync();
        Task<IEnumerable<StoreProduct>> SearchProductsAsync(string searchTerm, double latitude, double longitude);
        Task<IEnumerable<StoreProduct>> GetFeaturedProductsAsync(double latitude, double longitude);
        Task<IEnumerable<StoreProduct>> GetPopularProductsAsync(double latitude, double longitude);
    }
}