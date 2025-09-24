using Microsoft.AspNetCore.SignalR;
using NabdAlHayy.Web.Hubs;
using NabdAlHayy.Web.Models;
using NabdAlHayy.Web.Data;
using Microsoft.EntityFrameworkCore;

namespace NabdAlHayy.Web.Services
{
    public class NotificationService : INotificationService
    {
        private readonly IHubContext<OrderHub> _hubContext;
        private readonly ApplicationDbContext _context;

        public NotificationService(IHubContext<OrderHub> hubContext, ApplicationDbContext context)
        {
            _hubContext = hubContext;
            _context = context;
        }

        public async Task SendOrderConfirmationAsync(int orderId)
        {
            var order = await _context.Orders
                .Include(o => o.Customer)
                .Include(o => o.Store)
                .FirstOrDefaultAsync(o => o.Id == orderId);

            if (order == null) return;

            var notification = new
            {
                OrderId = orderId,
                Message = "تم تأكيد طلبك بنجاح",
                OrderNumber = order.OrderNumber,
                StoreName = order.Store?.Name,
                Timestamp = DateTime.UtcNow,
                Type = "OrderConfirmation"
            };

            // Notify customer
            await _hubContext.Clients.Group($"Customer_{order.CustomerId}")
                .SendAsync("OrderConfirmation", notification);
        }

        public async Task SendOrderStatusUpdateAsync(int orderId, string status)
        {
            var order = await _context.Orders
                .Include(o => o.Customer)
                .Include(o => o.Store)
                .Include(o => o.Driver)
                .FirstOrDefaultAsync(o => o.Id == orderId);

            if (order == null) return;

            var notification = new
            {
                OrderId = orderId,
                Status = status,
                StatusText = GetStatusText(status),
                OrderNumber = order.OrderNumber,
                StoreName = order.Store?.Name,
                Timestamp = DateTime.UtcNow,
                Type = "OrderStatusUpdate"
            };

            // Notify customer
            await _hubContext.Clients.Group($"Customer_{order.CustomerId}")
                .SendAsync("OrderStatusChanged", notification);

            // Notify store
            if (order.Store != null)
            {
                await _hubContext.Clients.Group($"Store_{order.Store.Id}")
                    .SendAsync("OrderStatusChanged", notification);
            }

            // Notify driver if assigned
            if (!string.IsNullOrEmpty(order.DriverId))
            {
                await _hubContext.Clients.Group($"Driver_{order.DriverId}")
                    .SendAsync("OrderStatusChanged", notification);
            }

            // Notify admin
            await _hubContext.Clients.Group("Admin")
                .SendAsync("OrderStatusChanged", notification);
        }

        public async Task SendDeliveryNotificationAsync(int orderId)
        {
            var order = await _context.Orders
                .Include(o => o.Customer)
                .Include(o => o.Store)
                .FirstOrDefaultAsync(o => o.Id == orderId);

            if (order == null) return;

            var notification = new
            {
                OrderId = orderId,
                Message = "طلبك في الطريق إليك",
                OrderNumber = order.OrderNumber,
                StoreName = order.Store?.Name,
                EstimatedTime = "15-30 دقيقة",
                Timestamp = DateTime.UtcNow,
                Type = "DeliveryNotification"
            };

            // Notify customer
            await _hubContext.Clients.Group($"Customer_{order.CustomerId}")
                .SendAsync("DeliveryNotification", notification);
        }

        public async Task NotifyStoreOfNewOrderAsync(int orderId, int storeId)
        {
            var order = await _context.Orders
                .Include(o => o.Customer)
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .FirstOrDefaultAsync(o => o.Id == orderId);

            if (order == null) return;

            var notification = new
            {
                OrderId = orderId,
                Message = "طلب جديد وارد",
                OrderNumber = order.OrderNumber,
                CustomerName = $"{order.Customer?.FirstName} {order.Customer?.LastName}",
                ItemCount = order.OrderItems?.Count ?? 0,
                TotalAmount = order.TotalAmount,
                Timestamp = DateTime.UtcNow,
                Type = "NewOrder",
                Sound = true
            };

            // Notify store
            await _hubContext.Clients.Group($"Store_{storeId}")
                .SendAsync("NewOrderNotification", notification);

            // Notify admin
            await _hubContext.Clients.Group("Admin")
                .SendAsync("NewOrderNotification", notification);
        }

        public async Task NotifyDriverOfOrderAssignmentAsync(int orderId, string driverId)
        {
            var order = await _context.Orders
                .Include(o => o.Store)
                .Include(o => o.Customer)
                .FirstOrDefaultAsync(o => o.Id == orderId);

            if (order == null) return;

            var notification = new
            {
                OrderId = orderId,
                Message = "تم تعيينك لتوصيل طلب جديد",
                OrderNumber = order.OrderNumber,
                StoreName = order.Store?.Name,
                CustomerName = $"{order.Customer?.FirstName} {order.Customer?.LastName}",
                DeliveryAddress = order.DeliveryAddress,
                TotalAmount = order.TotalAmount,
                Timestamp = DateTime.UtcNow,
                Type = "OrderAssignment",
                Sound = true
            };

            // Notify driver
            await _hubContext.Clients.Group($"Driver_{driverId}")
                .SendAsync("OrderAssigned", notification);
        }

        private string GetStatusText(string status)
        {
            return status switch
            {
                "Pending" => "في الانتظار",
                "Confirmed" => "مؤكد",
                "Preparing" => "قيد التحضير",
                "ReadyForPickup" => "جاهز للاستلام",
                "OutForDelivery" => "في الطريق",
                "Delivered" => "تم التسليم",
                "Cancelled" => "ملغي",
                "Refunded" => "مسترد",
                _ => "غير معروف"
            };
        }
    }
}