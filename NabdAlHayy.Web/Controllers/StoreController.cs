using Microsoft.AspNetCore.Mvc;
using NabdAlHayy.Web.Services;
using NabdAlHayy.Web.ViewModels;

namespace NabdAlHayy.Web.Controllers
{
    public class StoreController : Controller
    {
        private readonly IStoreService _storeService;
        private readonly IProductService _productService;
        private readonly ILogger<StoreController> _logger;

        public StoreController(
            IStoreService storeService,
            IProductService productService,
            ILogger<StoreController> logger)
        {
            _storeService = storeService;
            _productService = productService;
            _logger = logger;
        }

        public async Task<IActionResult> Index(int? categoryId, string? search, double? lat, double? lng)
        {
            // Get user location from session if not provided
            if (!lat.HasValue || !lng.HasValue)
            {
                var sessionLat = HttpContext.Session.GetString("UserLatitude");
                var sessionLng = HttpContext.Session.GetString("UserLongitude");
                
                if (!string.IsNullOrEmpty(sessionLat) && !string.IsNullOrEmpty(sessionLng))
                {
                    lat = double.Parse(sessionLat);
                    lng = double.Parse(sessionLng);
                }
            }

            if (!lat.HasValue || !lng.HasValue)
            {
                // Redirect to home to get location
                return RedirectToAction("Index", "Home");
            }

            var model = new StoreListViewModel
            {
                CategoryId = categoryId,
                SearchTerm = search,
                UserLatitude = lat.Value,
                UserLongitude = lng.Value
            };

            // Get store categories for filter
            var categories = await _storeService.GetStoreCategoriesAsync();
            model.Categories = categories.Select(c => new StoreCategoryViewModel
            {
                Id = c.Id,
                Name = c.Name,
                NameArabic = c.NameArabic,
                IconUrl = c.IconUrl,
                ColorCode = c.ColorCode
            }).ToList();

            // Get stores based on filters
            IEnumerable<NabdAlHayy.Web.Models.Store> stores;

            if (!string.IsNullOrEmpty(search))
            {
                stores = await _storeService.SearchStoresAsync(search, lat.Value, lng.Value);
            }
            else if (categoryId.HasValue)
            {
                stores = await _storeService.GetStoresByCategoryAsync(categoryId.Value, lat.Value, lng.Value);
            }
            else
            {
                stores = await _storeService.GetStoresByLocationAsync(lat.Value, lng.Value);
            }

            model.Stores = stores.Select(s => new StoreViewModel
            {
                Id = s.Id,
                Name = s.Name,
                Description = s.Description,
                ImageUrl = s.ImageUrl,
                CategoryName = s.Category?.Name ?? string.Empty,
                DeliveryFee = s.DeliveryFee,
                EstimatedDeliveryTime = s.EstimatedDeliveryTimeMinutes,
                IsOpen = _storeService.IsStoreOpenAsync(s.Id).Result
            }).ToList();

            return View(model);
        }

        public async Task<IActionResult> Details(int id, double? lat, double? lng)
        {
            var store = await _storeService.GetStoreByIdAsync(id);
            if (store == null)
            {
                return NotFound();
            }

            // Get user location from session if not provided
            if (!lat.HasValue || !lng.HasValue)
            {
                var sessionLat = HttpContext.Session.GetString("UserLatitude");
                var sessionLng = HttpContext.Session.GetString("UserLongitude");
                
                if (!string.IsNullOrEmpty(sessionLat) && !string.IsNullOrEmpty(sessionLng))
                {
                    lat = double.Parse(sessionLat);
                    lng = double.Parse(sessionLng);
                }
            }

            var model = new StoreDetailsViewModel
            {
                Id = store.Id,
                Name = store.Name,
                Description = store.Description,
                ImageUrl = store.ImageUrl,
                Address = store.Address,
                PhoneNumber = store.PhoneNumber,
                Email = store.Email,
                CategoryName = store.Category?.Name ?? string.Empty,
                DeliveryFee = store.DeliveryFee,
                MinimumOrderAmount = store.MinimumOrderAmount,
                EstimatedDeliveryTime = store.EstimatedDeliveryTimeMinutes,
                IsOpen = await _storeService.IsStoreOpenAsync(store.Id),
                OpeningTime = store.OpeningTime,
                ClosingTime = store.ClosingTime,
                IsOpen24Hours = store.IsOpen24Hours,
                Latitude = store.Latitude,
                Longitude = store.Longitude
            };

            // Get store products
            var products = await _productService.GetProductsByStoreAsync(id);
            model.Products = products.Select(sp => new ProductViewModel
            {
                Id = sp.ProductId,
                StoreProductId = sp.Id,
                Name = sp.Product.Name,
                NameArabic = sp.Product.NameArabic,
                Description = sp.Product.Description,
                ImageUrl = sp.Product.ImageUrl,
                Brand = sp.Product.Brand,
                Price = sp.Price,
                DiscountedPrice = sp.DiscountedPrice,
                Unit = sp.Unit,
                UnitSize = sp.UnitSize,
                StockQuantity = sp.StockQuantity,
                IsAvailable = sp.IsAvailable,
                IsFeatured = sp.IsFeatured,
                StoreName = store.Name,
                StoreId = store.Id
            }).ToList();

            // Group products by category
            var productCategories = await _productService.GetProductCategoriesAsync();
            model.ProductCategories = productCategories.Select(c => new ProductCategoryViewModel
            {
                Id = c.Id,
                Name = c.Name,
                NameArabic = c.NameArabic,
                Products = model.Products.Where(p => products.First(sp => sp.Id == p.StoreProductId).Product.CategoryId == c.Id).ToList()
            }).Where(c => c.Products.Any()).ToList();

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Search(string term, double lat, double lng)
        {
            if (string.IsNullOrEmpty(term))
            {
                return Json(new { stores = new object[0], products = new object[0] });
            }

            var stores = await _storeService.SearchStoresAsync(term, lat, lng);
            var products = await _productService.SearchProductsAsync(term, lat, lng);

            var result = new
            {
                stores = stores.Take(5).Select(s => new
                {
                    id = s.Id,
                    name = s.Name,
                    category = s.Category?.Name,
                    deliveryFee = s.DeliveryFee,
                    estimatedTime = s.EstimatedDeliveryTimeMinutes
                }),
                products = products.Take(10).Select(sp => new
                {
                    id = sp.Id,
                    productId = sp.ProductId,
                    name = sp.Product.Name,
                    price = sp.Price,
                    discountedPrice = sp.DiscountedPrice,
                    storeName = sp.Store.Name,
                    storeId = sp.StoreId,
                    imageUrl = sp.Product.ImageUrl
                })
            };

            return Json(result);
        }
    }

    public class StoreListViewModel
    {
        public int? CategoryId { get; set; }
        public string? SearchTerm { get; set; }
        public double UserLatitude { get; set; }
        public double UserLongitude { get; set; }
        public List<StoreCategoryViewModel> Categories { get; set; } = new();
        public List<StoreViewModel> Stores { get; set; } = new();
    }

    public class StoreDetailsViewModel : StoreViewModel
    {
        public string Address { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public decimal MinimumOrderAmount { get; set; }
        public TimeSpan OpeningTime { get; set; }
        public TimeSpan ClosingTime { get; set; }
        public bool IsOpen24Hours { get; set; }
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public List<ProductViewModel> Products { get; set; } = new();
        public List<ProductCategoryViewModel> ProductCategories { get; set; } = new();
    }

    public class ProductCategoryViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string NameArabic { get; set; } = string.Empty;
        public List<ProductViewModel> Products { get; set; } = new();
    }
}