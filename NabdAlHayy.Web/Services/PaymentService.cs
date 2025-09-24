using Microsoft.EntityFrameworkCore;
using NabdAlHayy.Web.Data;
using NabdAlHayy.Web.Models;

namespace NabdAlHayy.Web.Services
{
    public class PaymentService : IPaymentService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<PaymentService> _logger;

        public PaymentService(ApplicationDbContext context, ILogger<PaymentService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<bool> ProcessPaymentAsync(Order order, PaymentMethod method, string? cardToken = null)
        {
            try
            {
                var payment = new Payment
                {
                    OrderId = order.Id,
                    Amount = order.TotalAmount,
                    Method = method,
                    Status = method == PaymentMethod.CashOnDelivery ? PaymentStatus.CashOnDelivery : PaymentStatus.Pending,
                    PaymentDate = DateTime.UtcNow
                };

                if (method == PaymentMethod.CashOnDelivery)
                {
                    payment.Status = PaymentStatus.CashOnDelivery;
                    order.PaymentStatus = PaymentStatus.CashOnDelivery;
                }
                else
                {
                    // Here you would integrate with actual payment gateway
                    // For now, simulating successful payment
                    payment.Status = PaymentStatus.Paid;
                    payment.ProcessedAt = DateTime.UtcNow;
                    payment.TransactionId = Guid.NewGuid().ToString();
                    payment.PaymentGateway = "SimulatedGateway";
                    order.PaymentStatus = PaymentStatus.Paid;
                }

                _context.Payments.Add(payment);
                await _context.SaveChangesAsync();

                _logger.LogInformation($"Payment processed for order {order.Id}. Method: {method}, Status: {payment.Status}");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error processing payment for order {order.Id}");
                return false;
            }
        }

        public async Task<bool> RefundPaymentAsync(int paymentId, decimal amount)
        {
            try
            {
                var payment = await _context.Payments.FindAsync(paymentId);
                if (payment == null || payment.Status != PaymentStatus.Paid)
                {
                    return false;
                }

                // Here you would integrate with actual payment gateway for refund
                // For now, simulating successful refund
                payment.Status = PaymentStatus.Refunded;
                payment.Notes = $"Refunded amount: {amount:C}";

                await _context.SaveChangesAsync();

                _logger.LogInformation($"Payment {paymentId} refunded. Amount: {amount:C}");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error refunding payment {paymentId}");
                return false;
            }
        }

        public async Task<Payment?> GetPaymentByIdAsync(int paymentId)
        {
            return await _context.Payments
                .Include(p => p.Order)
                .FirstOrDefaultAsync(p => p.Id == paymentId);
        }

        public async Task<IEnumerable<Payment>> GetOrderPaymentsAsync(int orderId)
        {
            return await _context.Payments
                .Where(p => p.OrderId == orderId)
                .OrderByDescending(p => p.PaymentDate)
                .ToListAsync();
        }
    }
}