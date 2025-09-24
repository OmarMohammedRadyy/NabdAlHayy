using Microsoft.AspNetCore.Mvc;
using NabdAlHayy.Web.Services;

namespace NabdAlHayy.Web.Controllers
{
    public class CartController : Controller
    {
        private readonly ICartService _cartService;
        private readonly IProductService _productService;
        private readonly ILogger<CartController> _logger;

        public CartController(
            ICartService cartService,
            IProductService productService,
            ILogger<CartController> logger)
        {
            _cartService = cartService;
            _productService = productService;
            _logger = logger;
        }

        public async Task<IActionResult> Index()
        {
            var sessionId = HttpContext.Session.Id;
            var cart = await _cartService.GetCartAsync(sessionId);
            return View(cart);
        }

        [HttpPost]
        public async Task<IActionResult> AddToCart(int storeProductId, int quantity = 1)
        {
            try
            {
                var sessionId = HttpContext.Session.Id;
                await _cartService.AddToCartAsync(sessionId, storeProductId, quantity);
                
                var cart = await _cartService.GetCartAsync(sessionId);
                
                return Json(new 
                { 
                    success = true, 
                    message = "Item added to cart",
                    cartCount = cart.ItemCount,
                    cartTotal = cart.Total
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error adding item {storeProductId} to cart");
                return Json(new { success = false, message = "Error adding item to cart" });
            }
        }

        [HttpPost]
        public async Task<IActionResult> UpdateQuantity(int storeProductId, int quantity)
        {
            try
            {
                var sessionId = HttpContext.Session.Id;
                await _cartService.UpdateCartItemAsync(sessionId, storeProductId, quantity);
                
                var cart = await _cartService.GetCartAsync(sessionId);
                
                return Json(new 
                { 
                    success = true,
                    cartCount = cart.ItemCount,
                    cartTotal = cart.Total,
                    subtotal = cart.SubTotal,
                    deliveryFee = cart.DeliveryFee
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error updating quantity for item {storeProductId}");
                return Json(new { success = false, message = "Error updating item quantity" });
            }
        }

        [HttpPost]
        public async Task<IActionResult> RemoveItem(int storeProductId)
        {
            try
            {
                var sessionId = HttpContext.Session.Id;
                await _cartService.RemoveFromCartAsync(sessionId, storeProductId);
                
                var cart = await _cartService.GetCartAsync(sessionId);
                
                return Json(new 
                { 
                    success = true,
                    message = "Item removed from cart",
                    cartCount = cart.ItemCount,
                    cartTotal = cart.Total
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error removing item {storeProductId} from cart");
                return Json(new { success = false, message = "Error removing item from cart" });
            }
        }

        [HttpPost]
        public async Task<IActionResult> ClearCart()
        {
            try
            {
                var sessionId = HttpContext.Session.Id;
                await _cartService.ClearCartAsync(sessionId);
                
                return Json(new { success = true, message = "Cart cleared" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error clearing cart");
                return Json(new { success = false, message = "Error clearing cart" });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetCartCount()
        {
            try
            {
                var sessionId = HttpContext.Session.Id;
                var cart = await _cartService.GetCartAsync(sessionId);
                
                return Json(new { count = cart.ItemCount, total = cart.Total });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting cart count");
                return Json(new { count = 0, total = 0 });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetCartSummary()
        {
            try
            {
                var sessionId = HttpContext.Session.Id;
                var cart = await _cartService.GetCartAsync(sessionId);
                
                return PartialView("_CartSummary", cart);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting cart summary");
                return PartialView("_CartSummary", new NabdAlHayy.Web.ViewModels.CartViewModel());
            }
        }
    }
}