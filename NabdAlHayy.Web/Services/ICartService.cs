using NabdAlHayy.Web.Models;
using NabdAlHayy.Web.ViewModels;

namespace NabdAlHayy.Web.Services
{
    public interface ICartService
    {
        Task<CartViewModel> GetCartAsync(string sessionId);
        Task AddToCartAsync(string sessionId, int storeProductId, int quantity);
        Task UpdateCartItemAsync(string sessionId, int storeProductId, int quantity);
        Task RemoveFromCartAsync(string sessionId, int storeProductId);
        Task ClearCartAsync(string sessionId);
        Task<decimal> GetCartTotalAsync(string sessionId);
        Task<bool> ValidateCartAsync(string sessionId);
    }
}