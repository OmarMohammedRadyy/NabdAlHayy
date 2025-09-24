using NabdAlHayy.Web.Models;

namespace NabdAlHayy.Web.Services
{
    public interface IPaymentService
    {
        Task<bool> ProcessPaymentAsync(Order order, PaymentMethod method, string? cardToken = null);
        Task<bool> RefundPaymentAsync(int paymentId, decimal amount);
        Task<Payment?> GetPaymentByIdAsync(int paymentId);
        Task<IEnumerable<Payment>> GetOrderPaymentsAsync(int orderId);
    }
}