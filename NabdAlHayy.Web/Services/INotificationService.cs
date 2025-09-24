namespace NabdAlHayy.Web.Services
{
    public interface INotificationService
    {
        Task SendOrderConfirmationAsync(int orderId);
        Task SendOrderStatusUpdateAsync(int orderId, string status);
        Task SendDeliveryNotificationAsync(int orderId);
        Task NotifyStoreOfNewOrderAsync(int orderId, int storeId);
        Task NotifyDriverOfOrderAssignmentAsync(int orderId, string driverId);
    }
}