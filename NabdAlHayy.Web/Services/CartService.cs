using Microsoft.EntityFrameworkCore;
using NabdAlHayy.Web.Data;
using NabdAlHayy.Web.ViewModels;
using System.Text.Json;

namespace NabdAlHayy.Web.Services
{
    public class CartService : ICartService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<CartService> _logger;

        public CartService(ApplicationDbContext context, ILogger<CartService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<CartViewModel> GetCartAsync(string sessionId)
        {
            var cartKey = $"cart_{sessionId}";
            var cartJson = await GetCartDataAsync(cartKey);
            
            if (string.IsNullOrEmpty(cartJson))
            {
                return new CartViewModel();
            }

            try
            {
                var cartItems = JsonSerializer.Deserialize<List<CartItemData>>(cartJson) ?? new List<CartItemData>();
                var cart = new CartViewModel();

                foreach (var item in cartItems)
                {
                    var storeProduct = await _context.StoreProducts
                        .Include(sp => sp.Product)
                        .Include(sp => sp.Store)
                        .FirstOrDefaultAsync(sp => sp.Id == item.StoreProductId);

                    if (storeProduct != null)
                    {
                        var cartItem = new CartItemViewModel
                        {
                            StoreProductId = storeProduct.Id,
                            StoreId = storeProduct.StoreId,
                            StoreName = storeProduct.Store.Name,
                            ProductId = storeProduct.ProductId,
                            ProductName = storeProduct.Product.Name,
                            ProductImage = storeProduct.Product.ImageUrl,
                            Quantity = item.Quantity,
                            UnitPrice = storeProduct.Price,
                            DiscountedPrice = storeProduct.DiscountedPrice ?? storeProduct.Price,
                            Unit = storeProduct.Unit,
                            UnitSize = storeProduct.UnitSize,
                            IsAvailable = storeProduct.IsAvailable && storeProduct.StockQuantity >= item.Quantity,
                            StockQuantity = storeProduct.StockQuantity
                        };

                        cartItem.TotalPrice = cartItem.DiscountedPrice * cartItem.Quantity;
                        cart.Items.Add(cartItem);
                    }
                }

                cart.SubTotal = cart.Items.Sum(i => i.TotalPrice);
                cart.ItemCount = cart.Items.Sum(i => i.Quantity);
                cart.DeliveryFee = await CalculateDeliveryFeeAsync(cart.Items);
                cart.Total = cart.SubTotal + cart.DeliveryFee;

                cart.StoreNames = cart.Items.GroupBy(i => i.StoreId)
                    .ToDictionary(g => g.Key, g => g.First().StoreName);

                return cart;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deserializing cart data");
                return new CartViewModel();
            }
        }

        public async Task AddToCartAsync(string sessionId, int storeProductId, int quantity)
        {
            var cartKey = $"cart_{sessionId}";
            var cartJson = await GetCartDataAsync(cartKey);
            var cartItems = string.IsNullOrEmpty(cartJson) 
                ? new List<CartItemData>()
                : JsonSerializer.Deserialize<List<CartItemData>>(cartJson) ?? new List<CartItemData>();

            var existingItem = cartItems.FirstOrDefault(i => i.StoreProductId == storeProductId);
            if (existingItem != null)
            {
                existingItem.Quantity += quantity;
            }
            else
            {
                cartItems.Add(new CartItemData { StoreProductId = storeProductId, Quantity = quantity });
            }

            await SaveCartDataAsync(cartKey, JsonSerializer.Serialize(cartItems));
        }

        public async Task UpdateCartItemAsync(string sessionId, int storeProductId, int quantity)
        {
            var cartKey = $"cart_{sessionId}";
            var cartJson = await GetCartDataAsync(cartKey);
            var cartItems = string.IsNullOrEmpty(cartJson)
                ? new List<CartItemData>()
                : JsonSerializer.Deserialize<List<CartItemData>>(cartJson) ?? new List<CartItemData>();

            var existingItem = cartItems.FirstOrDefault(i => i.StoreProductId == storeProductId);
            if (existingItem != null)
            {
                if (quantity <= 0)
                {
                    cartItems.Remove(existingItem);
                }
                else
                {
                    existingItem.Quantity = quantity;
                }
            }

            await SaveCartDataAsync(cartKey, JsonSerializer.Serialize(cartItems));
        }

        public async Task RemoveFromCartAsync(string sessionId, int storeProductId)
        {
            var cartKey = $"cart_{sessionId}";
            var cartJson = await GetCartDataAsync(cartKey);
            var cartItems = string.IsNullOrEmpty(cartJson)
                ? new List<CartItemData>()
                : JsonSerializer.Deserialize<List<CartItemData>>(cartJson) ?? new List<CartItemData>();

            var existingItem = cartItems.FirstOrDefault(i => i.StoreProductId == storeProductId);
            if (existingItem != null)
            {
                cartItems.Remove(existingItem);
            }

            await SaveCartDataAsync(cartKey, JsonSerializer.Serialize(cartItems));
        }

        public async Task ClearCartAsync(string sessionId)
        {
            var cartKey = $"cart_{sessionId}";
            await SaveCartDataAsync(cartKey, string.Empty);
        }

        public async Task<decimal> GetCartTotalAsync(string sessionId)
        {
            var cart = await GetCartAsync(sessionId);
            return cart.Total;
        }

        public async Task<bool> ValidateCartAsync(string sessionId)
        {
            var cart = await GetCartAsync(sessionId);
            return cart.Items.All(i => i.IsAvailable);
        }

        private async Task<decimal> CalculateDeliveryFeeAsync(List<CartItemViewModel> cartItems)
        {
            if (!cartItems.Any()) return 0;

            var storeIds = cartItems.Select(i => i.StoreId).Distinct();
            var stores = await _context.Stores
                .Where(s => storeIds.Contains(s.Id))
                .ToListAsync();

            var baseFee = stores.Min(s => s.DeliveryFee);
            var additionalStores = Math.Max(0, stores.Count - 1);
            var additionalFee = additionalStores * 5;

            return baseFee + additionalFee;
        }

        private static readonly Dictionary<string, string> _cartCache = new();

        private Task<string> GetCartDataAsync(string key)
        {
            _cartCache.TryGetValue(key, out var data);
            return Task.FromResult(data ?? string.Empty);
        }

        private Task SaveCartDataAsync(string key, string data)
        {
            if (string.IsNullOrEmpty(data))
            {
                _cartCache.Remove(key);
            }
            else
            {
                _cartCache[key] = data;
            }
            return Task.CompletedTask;
        }
    }

    public class CartItemData
    {
        public int StoreProductId { get; set; }
        public int Quantity { get; set; }
    }
}