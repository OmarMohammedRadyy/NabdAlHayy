using Microsoft.EntityFrameworkCore;
using NabdAlHayy.Web.Data;
using NabdAlHayy.Web.Models;
using NabdAlHayy.Web.ViewModels;

namespace NabdAlHayy.Web.Services
{
    public class OrderService : IOrderService
    {
        private readonly ApplicationDbContext _context;
        private readonly INotificationService _notificationService;
        private readonly ILogger<OrderService> _logger;

        public OrderService(
            ApplicationDbContext context,
            INotificationService notificationService,
            ILogger<OrderService> logger)
        {
            _context = context;
            _notificationService = notificationService;
            _logger = logger;
        }

        public async Task<Order> CreateOrderAsync(string customerId, int addressId, List<CartItemViewModel> cartItems)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // Calculate totals
                var subTotal = cartItems.Sum(item => item.TotalPrice);
                var deliveryFee = await CalculateDeliveryFeeAsync(cartItems);
                var total = subTotal + deliveryFee;

                // Create order
                var order = new Order
                {
                    OrderNumber = await GenerateOrderNumberAsync(),
                    CustomerId = customerId,
                    DeliveryAddressId = addressId,
                    TotalAmount = total,
                    DeliveryFee = deliveryFee,
                    Status = OrderStatus.Pending,
                    PaymentStatus = PaymentStatus.Pending,
                    OrderDate = DateTime.UtcNow,
                    EstimatedDeliveryTime = DateTime.UtcNow.AddMinutes(60) // Default 1 hour
                };

                _context.Orders.Add(order);
                await _context.SaveChangesAsync();

                // Create order items
                foreach (var cartItem in cartItems)
                {
                    var orderItem = new OrderItem
                    {
                        OrderId = order.Id,
                        StoreId = cartItem.StoreId,
                        StoreProductId = cartItem.StoreProductId,
                        ProductId = cartItem.ProductId,
                        ProductName = cartItem.ProductName,
                        Quantity = cartItem.Quantity,
                        UnitPrice = cartItem.UnitPrice,
                        TotalPrice = cartItem.TotalPrice,
                        Unit = cartItem.Unit,
                        UnitSize = cartItem.UnitSize
                    };

                    _context.OrderItems.Add(orderItem);
                }

                await _context.SaveChangesAsync();

                // Create initial status history
                var statusHistory = new OrderStatusHistory
                {
                    OrderId = order.Id,
                    Status = OrderStatus.Pending,
                    StatusDescription = "Order placed successfully",
                    CreatedAt = DateTime.UtcNow
                };

                _context.OrderStatusHistories.Add(statusHistory);
                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                // Send notifications to stores
                var storeIds = cartItems.Select(item => item.StoreId).Distinct();
                foreach (var storeId in storeIds)
                {
                    await _notificationService.NotifyStoreOfNewOrderAsync(order.Id, storeId);
                }

                // Send confirmation to customer
                await _notificationService.SendOrderConfirmationAsync(order.Id);

                _logger.LogInformation($"Order {order.OrderNumber} created successfully for customer {customerId}");
                return order;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, $"Error creating order for customer {customerId}");
                throw;
            }
        }

        public async Task<Order?> GetOrderByIdAsync(int orderId)
        {
            return await _context.Orders
                .Include(o => o.Customer)
                .Include(o => o.DeliveryAddress)
                .Include(o => o.Driver)
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Store)
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Product)
                .Include(o => o.Payments)
                .Include(o => o.StatusHistory)
                .FirstOrDefaultAsync(o => o.Id == orderId);
        }

        public async Task<IEnumerable<Order>> GetUserOrdersAsync(string userId)
        {
            return await _context.Orders
                .Include(o => o.DeliveryAddress)
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Store)
                .Where(o => o.CustomerId == userId)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();
        }

        public async Task<bool> UpdateOrderStatusAsync(int orderId, OrderStatus status, string? userId = null)
        {
            try
            {
                var order = await _context.Orders.FindAsync(orderId);
                if (order == null) return false;

                var oldStatus = order.Status;
                order.Status = status;

                // Update timestamps based on status
                if (status == OrderStatus.Delivered)
                {
                    order.ActualDeliveryTime = DateTime.UtcNow;
                }

                // Create status history
                var statusHistory = new OrderStatusHistory
                {
                    OrderId = orderId,
                    Status = status,
                    StatusDescription = GetStatusDescription(status),
                    UpdatedByUserId = userId,
                    CreatedAt = DateTime.UtcNow
                };

                _context.OrderStatusHistories.Add(statusHistory);
                await _context.SaveChangesAsync();

                // Send notification
                await _notificationService.SendOrderStatusUpdateAsync(orderId, status.ToString());

                _logger.LogInformation($"Order {orderId} status updated from {oldStatus} to {status}");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error updating order {orderId} status to {status}");
                return false;
            }
        }

        public async Task<bool> AssignDriverAsync(int orderId, string driverId)
        {
            try
            {
                var order = await _context.Orders.FindAsync(orderId);
                if (order == null) return false;

                order.DriverId = driverId;
                await _context.SaveChangesAsync();

                // Update status to out for delivery
                await UpdateOrderStatusAsync(orderId, OrderStatus.OutForDelivery, driverId);

                // Notify driver
                await _notificationService.NotifyDriverOfOrderAssignmentAsync(orderId, driverId);

                _logger.LogInformation($"Driver {driverId} assigned to order {orderId}");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error assigning driver {driverId} to order {orderId}");
                return false;
            }
        }

        public async Task<IEnumerable<Order>> GetOrdersForStoreAsync(int storeId)
        {
            return await _context.Orders
                .Include(o => o.Customer)
                .Include(o => o.DeliveryAddress)
                .Include(o => o.OrderItems.Where(oi => oi.StoreId == storeId))
                    .ThenInclude(oi => oi.Product)
                .Where(o => o.OrderItems.Any(oi => oi.StoreId == storeId))
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();
        }

        public async Task<IEnumerable<Order>> GetOrdersForDriverAsync(string driverId)
        {
            return await _context.Orders
                .Include(o => o.Customer)
                .Include(o => o.DeliveryAddress)
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Store)
                .Where(o => o.DriverId == driverId)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();
        }

        public async Task<bool> CancelOrderAsync(int orderId, string reason)
        {
            try
            {
                var order = await _context.Orders.FindAsync(orderId);
                if (order == null) return false;

                // Can only cancel if not yet delivered
                if (order.Status == OrderStatus.Delivered)
                {
                    return false;
                }

                order.Status = OrderStatus.Cancelled;
                order.CancelReason = reason;

                // Create status history
                var statusHistory = new OrderStatusHistory
                {
                    OrderId = orderId,
                    Status = OrderStatus.Cancelled,
                    StatusDescription = $"Order cancelled: {reason}",
                    CreatedAt = DateTime.UtcNow
                };

                _context.OrderStatusHistories.Add(statusHistory);
                await _context.SaveChangesAsync();

                // Send notification
                await _notificationService.SendOrderStatusUpdateAsync(orderId, "Cancelled");

                _logger.LogInformation($"Order {orderId} cancelled: {reason}");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error cancelling order {orderId}");
                return false;
            }
        }

        public async Task<string> GenerateOrderNumberAsync()
        {
            var today = DateTime.UtcNow.ToString("yyyyMMdd");
            var todayOrderCount = await _context.Orders
                .CountAsync(o => o.OrderDate.Date == DateTime.UtcNow.Date);
            
            return $"ORD-{today}-{(todayOrderCount + 1):D4}";
        }

        private async Task<decimal> CalculateDeliveryFeeAsync(List<CartItemViewModel> cartItems)
        {
            if (!cartItems.Any()) return 0;

            var storeIds = cartItems.Select(item => item.StoreId).Distinct();
            var stores = await _context.Stores
                .Where(s => storeIds.Contains(s.Id))
                .ToListAsync();

            // Base fee for the first store + additional fee for each additional store
            var baseFee = stores.Min(s => s.DeliveryFee);
            var additionalStores = Math.Max(0, stores.Count - 1);
            var additionalFee = additionalStores * 5; // 5 SR per additional store

            return baseFee + additionalFee;
        }

        private static string GetStatusDescription(OrderStatus status)
        {
            return status switch
            {
                OrderStatus.Pending => "Order received and pending confirmation",
                OrderStatus.Confirmed => "Order confirmed by store",
                OrderStatus.Preparing => "Order is being prepared",
                OrderStatus.ReadyForPickup => "Order is ready for pickup",
                OrderStatus.OutForDelivery => "Order is out for delivery",
                OrderStatus.Delivered => "Order has been delivered",
                OrderStatus.Cancelled => "Order has been cancelled",
                OrderStatus.Refunded => "Order has been refunded",
                _ => "Unknown status"
            };
        }
    }
}