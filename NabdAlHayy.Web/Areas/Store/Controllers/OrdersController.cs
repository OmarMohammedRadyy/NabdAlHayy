using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NabdAlHayy.Web.Models;
using NabdAlHayy.Web.Data;
using NabdAlHayy.Web.ViewModels;

namespace NabdAlHayy.Web.Areas.Store.Controllers
{
    public class OrdersController : BaseController
    {
        private readonly ApplicationDbContext _context;

        public OrdersController(
            UserManager<ApplicationUser> userManager,
            ApplicationDbContext context) : base(userManager)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string status = "", DateTime? dateFrom = null, DateTime? dateTo = null, int page = 1, int pageSize = 10)
        {
            var user = await GetCurrentUserAsync();
            var store = await _context.Stores.FirstOrDefaultAsync(s => s.OwnerId == user.Id);

            if (store == null)
            {
                return RedirectToAction("Create", "Setup");
            }

            var query = _context.Orders
                .Where(o => o.OrderItems.Any(oi => oi.StoreProduct.StoreId == store.Id))
                .Include(o => o.Customer)
                .Include(o => o.Driver)
                .Include(o => o.DeliveryAddress)
                .AsQueryable();

            // Apply filters
            if (!string.IsNullOrEmpty(status) && Enum.TryParse<OrderStatus>(status, out var orderStatus))
            {
                query = query.Where(o => o.Status == orderStatus);
            }

            if (dateFrom.HasValue)
            {
                query = query.Where(o => o.OrderDate.Date >= dateFrom.Value.Date);
            }

            if (dateTo.HasValue)
            {
                query = query.Where(o => o.OrderDate.Date <= dateTo.Value.Date);
            }

            var totalOrders = await query.CountAsync();
            var totalPages = (int)Math.Ceiling((double)totalOrders / pageSize);

            var orders = await query
                .OrderByDescending(o => o.OrderDate)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(o => new OrderViewModel
                {
                    Id = o.Id.ToString(),
                    OrderNumber = o.OrderNumber,
                    CustomerName = o.Customer.FullName,
                    CustomerPhone = o.Customer.PhoneNumber,
                    TotalAmount = o.TotalAmount,
                    Status = o.Status,
                    CreatedAt = o.OrderDate,
                    DriverName = o.Driver != null ? o.Driver.FullName : null,
                    DeliveryAddress = o.DeliveryAddress.FullAddress
                })
                .ToListAsync();

            // Get statistics
            var pendingOrders = await _context.Orders
                .Where(o => o.OrderItems.Any(oi => oi.StoreProduct.StoreId == store.Id) && (o.Status == OrderStatus.Pending || o.Status == OrderStatus.Confirmed))
                .CountAsync();

            var completedOrders = await _context.Orders
                .Where(o => o.OrderItems.Any(oi => oi.StoreProduct.StoreId == store.Id) && o.Status == OrderStatus.Delivered)
                .CountAsync();

            var cancelledOrders = await _context.Orders
                .Where(o => o.OrderItems.Any(oi => oi.StoreProduct.StoreId == store.Id) && o.Status == OrderStatus.Cancelled)
                .CountAsync();

            var totalRevenue = await _context.Orders
                .Where(o => o.OrderItems.Any(oi => oi.StoreProduct.StoreId == store.Id) && o.Status == OrderStatus.Delivered)
                .SumAsync(o => o.TotalAmount);

            var viewModel = new StoreOrdersViewModel
            {
                Orders = orders,
                TotalOrders = totalOrders,
                PendingOrders = pendingOrders,
                CompletedOrders = completedOrders,
                CancelledOrders = cancelledOrders,
                TotalRevenue = totalRevenue,
                StatusFilter = status,
                DateFromFilter = dateFrom,
                DateToFilter = dateTo,
                CurrentPage = page,
                TotalPages = totalPages,
                PageSize = pageSize
            };

            return View(viewModel);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var user = await GetCurrentUserAsync();
            var store = await _context.Stores.FirstOrDefaultAsync(s => s.OwnerId == user.Id);

            if (store == null)
            {
                return NotFound();
            }

            var order = await _context.Orders
                .Include(o => o.Customer)
                .Include(o => o.Driver)
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Product)
                .FirstOrDefaultAsync(o => o.Id == id && o.OrderItems.Any(oi => oi.StoreProduct.StoreId == store.Id));

            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }

        [HttpPost]
        public async Task<IActionResult> UpdateStatus(int orderId, OrderStatus status, string notes = "")
        {
            try
            {
                var user = await GetCurrentUserAsync();
                var store = await _context.Stores.FirstOrDefaultAsync(s => s.OwnerId == user.Id);

                if (store == null)
                {
                    return Json(new { success = false, message = "Store not found" });
                }

                var order = await _context.Orders
                    .Include(o => o.OrderItems)
                        .ThenInclude(oi => oi.StoreProduct)
                    .FirstOrDefaultAsync(o => o.Id == orderId && o.OrderItems.Any(oi => oi.StoreProduct.StoreId == store.Id));

                if (order == null)
                {
                    return Json(new { success = false, message = "Order not found" });
                }

                // Validate status transition
                if (!IsValidStatusTransition(order.Status, status))
                {
                    return Json(new { success = false, message = "Invalid status transition" });
                }

                order.Status = status;

                if (status == OrderStatus.ReadyForPickup)
                {
                    order.EstimatedDeliveryTime = DateTime.UtcNow.AddMinutes(30); // Estimate 30 minutes for delivery
                }
                else if (status == OrderStatus.Delivered)
                {
                    order.DeliveredAt = DateTime.UtcNow;
                }

                // Add status history (if you have this entity)
                // You can implement order status history tracking here

                await _context.SaveChangesAsync();

                SetSuccessMessage($"تم تحديث حالة الطلب إلى {GetStatusText(status)} بنجاح");

                return Json(new { success = true, message = "Order status updated successfully" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "An error occurred while updating order status" });
            }
        }

        [HttpPost]
        public async Task<IActionResult> AcceptOrder(int orderId)
        {
            return await UpdateStatus(orderId, OrderStatus.Confirmed);
        }

        [HttpPost]
        public async Task<IActionResult> StartPreparing(int orderId)
        {
            return await UpdateStatus(orderId, OrderStatus.Preparing);
        }

        [HttpPost]
        public async Task<IActionResult> MarkReady(int orderId)
        {
            return await UpdateStatus(orderId, OrderStatus.ReadyForPickup);
        }

        [HttpPost]
        public async Task<IActionResult> CancelOrder(int orderId, string reason = "")
        {
            try
            {
                var user = await GetCurrentUserAsync();
                var store = await _context.Stores.FirstOrDefaultAsync(s => s.OwnerId == user.Id);

                if (store == null)
                {
                    return Json(new { success = false, message = "Store not found" });
                }

                var order = await _context.Orders
                    .Include(o => o.OrderItems)
                        .ThenInclude(oi => oi.StoreProduct)
                    .FirstOrDefaultAsync(o => o.Id == orderId && o.OrderItems.Any(oi => oi.StoreProduct.StoreId == store.Id));

                if (order == null)
                {
                    return Json(new { success = false, message = "Order not found" });
                }

                if (order.Status == OrderStatus.Delivered || order.Status == OrderStatus.Cancelled)
                {
                    return Json(new { success = false, message = "Cannot cancel this order" });
                }

                order.Status = OrderStatus.Cancelled;
                // order.CancellationReason = reason; // Add this field to your Order entity if needed

                await _context.SaveChangesAsync();

                SetSuccessMessage("تم إلغاء الطلب بنجاح");

                return Json(new { success = true, message = "Order cancelled successfully" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "An error occurred while cancelling order" });
            }
        }

        private bool IsValidStatusTransition(OrderStatus currentStatus, OrderStatus newStatus)
        {
            // Define valid status transitions for store owners
            return currentStatus switch
            {
                OrderStatus.Pending => newStatus is OrderStatus.Confirmed or OrderStatus.Cancelled,
                OrderStatus.Confirmed => newStatus is OrderStatus.Preparing or OrderStatus.Cancelled,
                OrderStatus.Preparing => newStatus is OrderStatus.ReadyForPickup or OrderStatus.Cancelled,
                OrderStatus.ReadyForPickup => newStatus == OrderStatus.OutForDelivery, // This would be set by driver
                OrderStatus.OutForDelivery => newStatus == OrderStatus.Delivered, // This would be set by driver
                _ => false
            };
        }

        private string GetStatusText(OrderStatus status)
        {
            return status switch
            {
                OrderStatus.Pending => "في الانتظار",
                OrderStatus.Confirmed => "مؤكد",
                OrderStatus.Preparing => "قيد التحضير",
                OrderStatus.ReadyForPickup => "جاهز للاستلام",
                OrderStatus.OutForDelivery => "في الطريق",
                OrderStatus.Delivered => "تم التسليم",
                OrderStatus.Cancelled => "ملغي",
                _ => "غير معروف"
            };
        }
    }
}