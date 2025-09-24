using NabdAlHayy.Web.Models;
using NabdAlHayy.Web.ViewModels;

namespace NabdAlHayy.Web.Services
{
    public interface IOrderService
    {
        Task<Order> CreateOrderAsync(string customerId, int addressId, List<CartItemViewModel> cartItems);
        Task<Order?> GetOrderByIdAsync(int orderId);
        Task<IEnumerable<Order>> GetUserOrdersAsync(string userId);
        Task<bool> UpdateOrderStatusAsync(int orderId, OrderStatus status, string? userId = null);
        Task<bool> AssignDriverAsync(int orderId, string driverId);
        Task<IEnumerable<Order>> GetOrdersForStoreAsync(int storeId);
        Task<IEnumerable<Order>> GetOrdersForDriverAsync(string driverId);
        Task<bool> CancelOrderAsync(int orderId, string reason);
        Task<string> GenerateOrderNumberAsync();
    }
}