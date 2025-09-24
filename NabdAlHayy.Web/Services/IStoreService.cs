using NabdAlHayy.Web.Models;

namespace NabdAlHayy.Web.Services
{
    public interface IStoreService
    {
        Task<IEnumerable<Store>> GetStoresByLocationAsync(double latitude, double longitude, double radiusKm = 10);
        Task<Store?> GetStoreByIdAsync(int storeId);
        Task<IEnumerable<Store>> GetStoresByCategoryAsync(int categoryId, double latitude, double longitude);
        Task<IEnumerable<StoreCategory>> GetStoreCategoriesAsync();
        Task<bool> IsStoreOpenAsync(int storeId);
        Task<IEnumerable<Store>> SearchStoresAsync(string searchTerm, double latitude, double longitude);
    }
}