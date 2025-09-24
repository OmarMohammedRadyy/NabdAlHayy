using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using NabdAlHayy.Web.Models;
using NabdAlHayy.Web.Services;
using NabdAlHayy.Web.ViewModels;

namespace NabdAlHayy.Web.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;
    private readonly IStoreService _storeService;
    private readonly IProductService _productService;

    public HomeController(
        ILogger<HomeController> logger,
        IStoreService storeService,
        IProductService productService)
    {
        _logger = logger;
        _storeService = storeService;
        _productService = productService;
    }

    public async Task<IActionResult> Index(double? lat, double? lng)
    {
        var model = new HomeViewModel();

        // Get location from parameters or session
        if (lat.HasValue && lng.HasValue)
        {
            model.Location.Latitude = lat.Value;
            model.Location.Longitude = lng.Value;
            
            // Store location in session
            HttpContext.Session.SetString("UserLatitude", lat.Value.ToString());
            HttpContext.Session.SetString("UserLongitude", lng.Value.ToString());
        }
        else
        {
            // Try to get location from session
            var sessionLat = HttpContext.Session.GetString("UserLatitude");
            var sessionLng = HttpContext.Session.GetString("UserLongitude");
            
            if (!string.IsNullOrEmpty(sessionLat) && !string.IsNullOrEmpty(sessionLng))
            {
                model.Location.Latitude = double.Parse(sessionLat);
                model.Location.Longitude = double.Parse(sessionLng);
            }
        }

        // Load data based on location
        if (model.Location.Latitude.HasValue && model.Location.Longitude.HasValue)
        {
            model.Location.IsLocationEnabled = true;
            
            // Get store categories
            var categories = await _storeService.GetStoreCategoriesAsync();
            model.StoreCategories = categories.Select(c => new StoreCategoryViewModel
            {
                Id = c.Id,
                Name = c.Name,
                NameArabic = c.NameArabic,
                IconUrl = c.IconUrl,
                ColorCode = c.ColorCode
            }).ToList();

            // Get nearby stores
            var stores = await _storeService.GetStoresByLocationAsync(
                model.Location.Latitude.Value, 
                model.Location.Longitude.Value,
                10); // 10km radius

            var nearbyStoresData = new List<StoreViewModel>();
            foreach (var store in stores.Take(12))
            {
                var isOpen = await _storeService.IsStoreOpenAsync(store.Id);
                nearbyStoresData.Add(new StoreViewModel
                {
                    Id = store.Id,
                    Name = store.Name,
                    Description = store.Description,
                    ImageUrl = store.ImageUrl,
                    CategoryName = store.Category?.Name ?? string.Empty,
                    DeliveryFee = store.DeliveryFee,
                    EstimatedDeliveryTime = store.EstimatedDeliveryTimeMinutes,
                    IsOpen = isOpen
                });
            }
            model.NearbyStores = nearbyStoresData;

            // Get featured products
            var featuredProducts = await _productService.GetFeaturedProductsAsync(
                model.Location.Latitude.Value,
                model.Location.Longitude.Value);

            model.FeaturedProducts = featuredProducts.Select(sp => new ProductViewModel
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
                StoreName = sp.Store.Name,
                StoreId = sp.StoreId
            }).ToList();

            // Get popular products
            var popularProducts = await _productService.GetPopularProductsAsync(
                model.Location.Latitude.Value,
                model.Location.Longitude.Value);

            model.PopularProducts = popularProducts.Select(sp => new ProductViewModel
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
                StoreName = sp.Store.Name,
                StoreId = sp.StoreId
            }).ToList();
        }

        return View(model);
    }

    [HttpPost]
    public IActionResult SetLocation(double latitude, double longitude)
    {
        HttpContext.Session.SetString("UserLatitude", latitude.ToString());
        HttpContext.Session.SetString("UserLongitude", longitude.ToString());
        
        return Json(new { success = true });
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
