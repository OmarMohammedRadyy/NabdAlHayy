using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NabdAlHayy.Web.Data;
using NabdAlHayy.Web.Models;
using NabdAlHayy.Web.ViewModels;
using NabdAlHayy.Web.Services;

namespace NabdAlHayy.Web.Areas.Admin.Controllers
{
    public class OrdersController : BaseAdminController
    {
        private readonly ApplicationDbContext _context;
        private readonly IOrderService _orderService;
        private readonly INotificationService _notificationService;
        private readonly ILogger<OrdersController> _logger;

        public OrdersController(
            ApplicationDbContext context,
            IOrderService orderService,
            INotificationService notificationService,
            ILogger<OrdersController> logger)
        {
            _context = context;
            _orderService = orderService;
            _notificationService = notificationService;
            _logger = logger;
        }

        public async Task<IActionResult> Index(string? search, OrderStatus? status, PaymentStatus? paymentStatus, 
            DateTime? fromDate, DateTime? toDate, int page = 1, int pageSize = 20)
        {
            ViewData["Title"] = "Orders Management";
            
            var query = _context.Orders
                .Include(o => o.Customer)
                .Include(o => o.Driver)
                .Include(o => o.DeliveryAddress)
                .Include(o => o.OrderItems)
                .AsQueryable();

            // Apply filters
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(o => o.OrderNumber.Contains(search) || 
                                        o.Customer.FirstName.Contains(search) ||
                                        o.Customer.LastName.Contains(search) ||
                                        o.Customer.Email.Contains(search));
                ViewData["Search"] = search;
            }

            if (status.HasValue)
            {
                query = query.Where(o => o.Status == status.Value);
                ViewData["Status"] = status.Value;
            }

            if (paymentStatus.HasValue)
            {
                query = query.Where(o => o.PaymentStatus == paymentStatus.Value);
                ViewData["PaymentStatus"] = paymentStatus.Value;
            }

            if (fromDate.HasValue)
            {
                query = query.Where(o => o.OrderDate.Date >= fromDate.Value.Date);
                ViewData["FromDate"] = fromDate.Value.ToString("yyyy-MM-dd");
            }

            if (toDate.HasValue)
            {
                query = query.Where(o => o.OrderDate.Date <= toDate.Value.Date);
                ViewData["ToDate"] = toDate.Value.ToString("yyyy-MM-dd");
            }

            var totalOrders = await query.CountAsync();
            var orders = await query
                .OrderByDescending(o => o.OrderDate)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(o => new AdminOrderListViewModel
                {
                    Id = o.Id,
                    OrderNumber = o.OrderNumber,
                    CustomerName = $"{o.Customer.FirstName} {o.Customer.LastName}",
                    CustomerEmail = o.Customer.Email,
                    CustomerPhone = o.Customer.PhoneNumber ?? string.Empty,
                    TotalAmount = o.TotalAmount,
                    DeliveryFee = o.DeliveryFee,
                    Status = o.Status,
                    PaymentStatus = o.PaymentStatus,
                    OrderDate = o.OrderDate,
                    EstimatedDeliveryTime = o.EstimatedDeliveryTime,
                    ActualDeliveryTime = o.ActualDeliveryTime,
                    DriverName = o.Driver != null ? $"{o.Driver.FirstName} {o.Driver.LastName}" : null,
                    DeliveryAddress = o.DeliveryAddress != null ? 
                        $"{o.DeliveryAddress.Street}, {o.DeliveryAddress.City}" : string.Empty,
                    ItemCount = o.OrderItems.Sum(oi => oi.Quantity),
                    StoreCount = o.OrderItems.Select(oi => oi.StoreId).Distinct().Count()
                })
                .ToListAsync();

            // Get additional data for the view model
            var stores = await _context.Stores
                .Select(s => new StoreViewModel
                {
                    Id = s.Id,
                    Name = s.Name,
                    Description = s.Description ?? "",
                    ImageUrl = s.LogoUrl ?? "",
                    CategoryName = s.Category != null ? s.Category.Name : "",
                    DeliveryFee = s.DeliveryFee,
                    EstimatedDeliveryTime = s.EstimatedDeliveryTimeMinutes,
                    Distance = 0, // This would need to be calculated based on user location
                    IsOpen = s.IsOpen24Hours || (DateTime.Now.TimeOfDay >= s.OpeningTime && DateTime.Now.TimeOfDay <= s.ClosingTime),
                    Rating = 0, // This would need to be calculated from reviews
                    ReviewCount = 0 // This would need to be calculated from reviews
                })
                .ToListAsync();

            var availableDrivers = await _context.Users
                .Where(u => u.UserType == UserType.Driver && u.IsActive)
                .Select(u => new UserViewModel
                {
                    Id = u.Id,
                    FullName = $"{u.FirstName} {u.LastName}",
                    PhoneNumber = u.PhoneNumber ?? string.Empty
                })
                .ToListAsync();

            // Calculate statistics
            var completedOrders = await _context.Orders
                .CountAsync(o => o.Status == OrderStatus.Delivered);
            
            var pendingOrders = await _context.Orders
                .CountAsync(o => o.Status == OrderStatus.Pending || 
                               o.Status == OrderStatus.Confirmed || 
                               o.Status == OrderStatus.Preparing);

            var averageOrderValue = await _context.Orders
                .Where(o => o.Status == OrderStatus.Delivered)
                .AverageAsync(o => (decimal?)o.TotalAmount) ?? 0;

            var viewModel = new OrdersManagementViewModel
            {
                Orders = orders.Select(o => new OrderViewModel
                {
                    Id = o.Id.ToString(),
                    OrderNumber = o.OrderNumber,
                    CustomerName = o.CustomerName,
                    CustomerPhone = o.CustomerPhone,
                    StoreName = "Multiple Stores", // This would need to be updated to get actual store name
                    TotalAmount = o.TotalAmount,
                    Status = o.Status,
                    CreatedAt = o.OrderDate,
                    DriverName = o.DriverName,
                    DeliveryAddress = o.DeliveryAddress
                }).ToList(),
                Stores = stores,
                AvailableDrivers = availableDrivers,
                TotalOrders = totalOrders,
                CompletedOrders = completedOrders,
                PendingOrders = pendingOrders,
                AverageOrderValue = averageOrderValue,
                CurrentPage = page,
                TotalPages = (int)Math.Ceiling((double)totalOrders / pageSize)
            };

            return View(viewModel);
        }

        public async Task<IActionResult> Details(int id)
        {
            ViewData["Title"] = "Order Details";
            
            var order = await _orderService.GetOrderByIdAsync(id);
            if (order == null)
            {
                SetErrorMessage("Order not found.");
                return RedirectToAction(nameof(Index));
            }

            return View(order);
        }

        [HttpPost]
        public async Task<IActionResult> UpdateStatus(int id, OrderStatus newStatus)
        {
            try
            {
                var success = await _orderService.UpdateOrderStatusAsync(id, newStatus, User.Identity?.Name);
                if (success)
                {
                    SetSuccessMessage($"Order status updated to {newStatus} successfully.");
                }
                else
                {
                    SetErrorMessage("Failed to update order status.");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error updating order {id} status to {newStatus}");
                SetErrorMessage("An error occurred while updating order status.");
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        public async Task<IActionResult> AssignDriver(int id, string driverId)
        {
            try
            {
                var success = await _orderService.AssignDriverAsync(id, driverId);
                if (success)
                {
                    SetSuccessMessage("Driver assigned successfully.");
                }
                else
                {
                    SetErrorMessage("Failed to assign driver.");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error assigning driver {driverId} to order {id}");
                SetErrorMessage("An error occurred while assigning driver.");
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        public async Task<IActionResult> CancelOrder(int id, string reason)
        {
            try
            {
                var success = await _orderService.CancelOrderAsync(id, reason);
                if (success)
                {
                    SetSuccessMessage("Order cancelled successfully.");
                }
                else
                {
                    SetErrorMessage("Failed to cancel order.");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error cancelling order {id} with reason: {reason}");
                SetErrorMessage("An error occurred while cancelling the order.");
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpGet]
        public async Task<IActionResult> GetAvailableDrivers()
        {
            try
            {
                var drivers = await _context.Users
                    .Where(u => u.UserType == UserType.Driver && u.IsActive)
                    .Select(u => new { 
                        Id = u.Id, 
                        Name = $"{u.FirstName} {u.LastName}",
                        Email = u.Email
                    })
                    .ToListAsync();

                return Json(drivers);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting available drivers");
                return Json(new { error = "Error loading drivers" });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetOrderStats()
        {
            try
            {
                var now = DateTime.Now;
                var today = now.Date;
                var thisWeek = today.AddDays(-(int)today.DayOfWeek);
                var thisMonth = new DateTime(today.Year, today.Month, 1);

                var stats = new
                {
                    TotalOrders = await _context.Orders.CountAsync(),
                    TodayOrders = await _context.Orders.CountAsync(o => o.OrderDate.Date == today),
                    WeekOrders = await _context.Orders.CountAsync(o => o.OrderDate >= thisWeek),
                    MonthOrders = await _context.Orders.CountAsync(o => o.OrderDate >= thisMonth),
                    PendingOrders = await _context.Orders.CountAsync(o => o.Status == OrderStatus.Pending),
                    ProcessingOrders = await _context.Orders.CountAsync(o => o.Status == OrderStatus.Preparing),
                    OutForDeliveryOrders = await _context.Orders.CountAsync(o => o.Status == OrderStatus.OutForDelivery),
                    DeliveredOrders = await _context.Orders.CountAsync(o => o.Status == OrderStatus.Delivered),
                    CancelledOrders = await _context.Orders.CountAsync(o => o.Status == OrderStatus.Cancelled),
                    TotalRevenue = await _context.Orders
                        .Where(o => o.Status == OrderStatus.Delivered)
                        .SumAsync(o => (decimal?)o.TotalAmount) ?? 0,
                    MonthRevenue = await _context.Orders
                        .Where(o => o.Status == OrderStatus.Delivered && o.OrderDate >= thisMonth)
                        .SumAsync(o => (decimal?)o.TotalAmount) ?? 0,
                    AverageOrderValue = await _context.Orders
                        .Where(o => o.Status == OrderStatus.Delivered)
                        .AverageAsync(o => (decimal?)o.TotalAmount) ?? 0
                };

                return Json(stats);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting order statistics");
                return Json(new { error = "Error loading statistics" });
            }
        }

        [HttpGet]
        public async Task<IActionResult> ExportOrders(string? search, OrderStatus? status, PaymentStatus? paymentStatus, 
            DateTime? fromDate, DateTime? toDate)
        {
            try
            {
                var query = _context.Orders
                    .Include(o => o.Customer)
                    .Include(o => o.Driver)
                    .Include(o => o.DeliveryAddress)
                    .Include(o => o.OrderItems)
                    .AsQueryable();

                // Apply same filters as Index
                if (!string.IsNullOrEmpty(search))
                {
                    query = query.Where(o => o.OrderNumber.Contains(search) || 
                                            o.Customer.FirstName.Contains(search) ||
                                            o.Customer.LastName.Contains(search) ||
                                            o.Customer.Email.Contains(search));
                }

                if (status.HasValue)
                {
                    query = query.Where(o => o.Status == status.Value);
                }

                if (paymentStatus.HasValue)
                {
                    query = query.Where(o => o.PaymentStatus == paymentStatus.Value);
                }

                if (fromDate.HasValue)
                {
                    query = query.Where(o => o.OrderDate.Date >= fromDate.Value.Date);
                }

                if (toDate.HasValue)
                {
                    query = query.Where(o => o.OrderDate.Date <= toDate.Value.Date);
                }

                var orders = await query
                    .OrderByDescending(o => o.OrderDate)
                    .ToListAsync();

                // Create CSV content
                var csvContent = "Order Number,Customer Name,Customer Email,Total Amount,Delivery Fee,Status,Payment Status,Order Date,Estimated Delivery,Actual Delivery,Driver,Items Count\n";
                foreach (var order in orders)
                {
                    var customerName = $"{order.Customer.FirstName} {order.Customer.LastName}";
                    var driverName = order.Driver != null ? $"{order.Driver.FirstName} {order.Driver.LastName}" : "";
                    var itemsCount = order.OrderItems.Sum(oi => oi.Quantity);
                    
                    csvContent += $"\"{order.OrderNumber}\",\"{customerName}\",\"{order.Customer.Email}\",\"{order.TotalAmount}\",\"{order.DeliveryFee}\",\"{order.Status}\",\"{order.PaymentStatus}\",\"{order.OrderDate:yyyy-MM-dd HH:mm}\",\"{order.EstimatedDeliveryTime:yyyy-MM-dd HH:mm}\",\"{(order.ActualDeliveryTime?.ToString("yyyy-MM-dd HH:mm") ?? "")}\",\"{driverName}\",\"{itemsCount}\"\n";
                }

                var bytes = System.Text.Encoding.UTF8.GetBytes(csvContent);
                var fileName = $"orders_export_{DateTime.Now:yyyyMMdd_HHmmss}.csv";

                return File(bytes, "text/csv", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error exporting orders");
                SetErrorMessage("An error occurred while exporting orders.");
                return RedirectToAction(nameof(Index));
            }
        }
    }
}