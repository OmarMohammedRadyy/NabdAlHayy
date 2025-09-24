using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using NabdAlHayy.Web.Models;
using NabdAlHayy.Web.Services;
using NabdAlHayy.Web.ViewModels;
using System.Security.Claims;

namespace NabdAlHayy.Web.Controllers
{
    [Authorize]
    public class OrderController : Controller
    {
        private readonly IOrderService _orderService;
        private readonly ICartService _cartService;
        private readonly IPaymentService _paymentService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<OrderController> _logger;

        public OrderController(
            IOrderService orderService,
            ICartService cartService,
            IPaymentService paymentService,
            UserManager<ApplicationUser> userManager,
            ILogger<OrderController> logger)
        {
            _orderService = orderService;
            _cartService = cartService;
            _paymentService = paymentService;
            _userManager = userManager;
            _logger = logger;
        }

        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null) return Unauthorized();

            var orders = await _orderService.GetUserOrdersAsync(userId);
            return View(orders);
        }

        public async Task<IActionResult> Details(int id)
        {
            var order = await _orderService.GetOrderByIdAsync(id);
            if (order == null) return NotFound();

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (order.CustomerId != userId && !User.IsInRole("Admin"))
            {
                return Forbid();
            }

            return View(order);
        }

        public async Task<IActionResult> Checkout()
        {
            var sessionId = HttpContext.Session.Id;
            var cart = await _cartService.GetCartAsync(sessionId);
            
            if (!cart.Items.Any())
            {
                TempData["Error"] = "Your cart is empty";
                return RedirectToAction("Index", "Cart");
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null) return Unauthorized();

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return NotFound();

            var model = new CheckoutViewModel
            {
                Cart = cart,
                Customer = user,
                Addresses = new List<AddressViewModel>()
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PlaceOrder(CheckoutViewModel model)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (userId == null) return Unauthorized();

                var sessionId = HttpContext.Session.Id;
                var cart = await _cartService.GetCartAsync(sessionId);
                
                if (!cart.Items.Any())
                {
                    TempData["Error"] = "Your cart is empty";
                    return RedirectToAction("Index", "Cart");
                }

                if (!await _cartService.ValidateCartAsync(sessionId))
                {
                    TempData["Error"] = "Some items in your cart are no longer available";
                    return RedirectToAction("Index", "Cart");
                }

                var cartItems = cart.Items.Select(item => new CartItemViewModel
                {
                    StoreProductId = item.StoreProductId,
                    StoreId = item.StoreId,
                    ProductId = item.ProductId,
                    ProductName = item.ProductName,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice,
                    TotalPrice = item.TotalPrice,
                    Unit = item.Unit,
                    UnitSize = item.UnitSize
                }).ToList();

                var order = await _orderService.CreateOrderAsync(userId, model.SelectedAddressId, cartItems);

                var paymentSuccess = await _paymentService.ProcessPaymentAsync(
                    order, 
                    model.PaymentMethod, 
                    model.CardToken);

                if (!paymentSuccess)
                {
                    TempData["Error"] = "Payment processing failed. Please try again.";
                    return RedirectToAction("Checkout");
                }

                await _cartService.ClearCartAsync(sessionId);

                TempData["Success"] = $"Order {order.OrderNumber} placed successfully!";
                return RedirectToAction("Details", new { id = order.Id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error placing order");
                TempData["Error"] = "An error occurred while placing your order. Please try again.";
                return RedirectToAction("Checkout");
            }
        }

        [HttpPost]
        public async Task<IActionResult> CancelOrder(int id, string reason)
        {
            try
            {
                var order = await _orderService.GetOrderByIdAsync(id);
                if (order == null) return NotFound();

                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (order.CustomerId != userId && !User.IsInRole("Admin"))
                {
                    return Forbid();
                }

                var success = await _orderService.CancelOrderAsync(id, reason);
                if (success)
                {
                    TempData["Success"] = "Order cancelled successfully";
                }
                else
                {
                    TempData["Error"] = "Unable to cancel order";
                }

                return RedirectToAction("Details", new { id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error cancelling order {id}");
                TempData["Error"] = "An error occurred while cancelling the order";
                return RedirectToAction("Details", new { id });
            }
        }

        [HttpGet]
        public async Task<IActionResult> Track(int id)
        {
            var order = await _orderService.GetOrderByIdAsync(id);
            if (order == null) return NotFound();

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (order.CustomerId != userId && !User.IsInRole("Admin"))
            {
                return Forbid();
            }

            return View(order);
        }
    }

    public class CheckoutViewModel
    {
        public CartViewModel Cart { get; set; } = new();
        public ApplicationUser Customer { get; set; } = null!;
        public List<AddressViewModel> Addresses { get; set; } = new();
        public int SelectedAddressId { get; set; }
        public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.CashOnDelivery;
        public string? CardToken { get; set; }
    }

    public class AddressViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string FullAddress { get; set; } = string.Empty;
        public bool IsDefault { get; set; }
    }
}