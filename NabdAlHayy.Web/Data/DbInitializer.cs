using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NabdAlHayy.Web.Models;

namespace NabdAlHayy.Web.Data
{
    public static class DbInitializer
    {
        public static async Task InitializeAsync(IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();
            var services = scope.ServiceProvider;
            
            try
            {
                var context = services.GetRequiredService<ApplicationDbContext>();
                var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
                var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

                // Ensure database is created
                await context.Database.EnsureCreatedAsync();

                // Seed roles
                await SeedRolesAsync(roleManager);

                // Seed users
                await SeedUsersAsync(userManager);

                // Seed data only if not already exists
                if (!context.Categories.Any())
                {
                    await SeedCategoriesAsync(context);
                }

                if (!context.StoreCategories.Any())
                {
                    await SeedStoreCategoriesAsync(context);
                }

                // Seed product categories
                if (!context.ProductCategories.Any())
                {
                    await SeedProductCategoriesAsync(context);
                }

                // Don't seed Stores to avoid foreign key conflicts during development
                // if (!context.Stores.Any())
                // {
                //     await SeedStoresAsync(context, userManager);
                // }

                // Temporarily disable product and order seeding
                // if (!context.Products.Any())
                // {
                //     await SeedProductsAsync(context);
                // }

                // if (!context.Orders.Any())
                // {
                //     await SeedOrdersAsync(context, userManager);
                // }

                await context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                var logger = services.GetRequiredService<ILogger<Program>>();
                logger.LogError(ex, "An error occurred while seeding the database.");
                throw;
            }
        }

        private static async Task SeedRolesAsync(RoleManager<IdentityRole> roleManager)
        {
            string[] roles = { "Admin", "StoreOwner", "Customer", "Driver" };

            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }
        }

        private static async Task SeedUsersAsync(UserManager<ApplicationUser> userManager)
        {
            // Create Admin User
            var adminEmail = "admin@nabdalhayy.com";
            if (await userManager.FindByEmailAsync(adminEmail) == null)
            {
                var adminUser = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    EmailConfirmed = true,
                    FirstName = "Admin",
                    LastName = "System",
                    PhoneNumber = "0500000000",
                    CreatedAt = DateTime.Now
                };

                var result = await userManager.CreateAsync(adminUser, "Admin@123");
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(adminUser, "Admin");
                }
            }

            // Create Store Owner Users
            var storeOwners = new[]
            {
                new { Email = "store1@nabdalhayy.com", FirstName = "أحمد", LastName = "المالك", Phone = "0501234567" },
                new { Email = "store2@nabdalhayy.com", FirstName = "فاطمة", LastName = "السعد", Phone = "0501234568" },
                new { Email = "store3@nabdalhayy.com", FirstName = "محمد", LastName = "العلي", Phone = "0501234569" }
            };

            foreach (var owner in storeOwners)
            {
                if (await userManager.FindByEmailAsync(owner.Email) == null)
                {
                    var storeUser = new ApplicationUser
                    {
                        UserName = owner.Email,
                        Email = owner.Email,
                        EmailConfirmed = true,
                        FirstName = owner.FirstName,
                        LastName = owner.LastName,
                        PhoneNumber = owner.Phone,
                        CreatedAt = DateTime.Now
                    };

                    var result = await userManager.CreateAsync(storeUser, "Store@123");
                    if (result.Succeeded)
                    {
                        await userManager.AddToRoleAsync(storeUser, "StoreOwner");
                    }
                }
            }

            // Create Customer Users
            var customers = new[]
            {
                new { Email = "customer1@example.com", FirstName = "سارة", LastName = "أحمد", Phone = "0502345678" },
                new { Email = "customer2@example.com", FirstName = "عبدالله", LastName = "محمد", Phone = "0502345679" },
                new { Email = "customer3@example.com", FirstName = "نور", LastName = "خالد", Phone = "0502345680" }
            };

            foreach (var customer in customers)
            {
                if (await userManager.FindByEmailAsync(customer.Email) == null)
                {
                    var customerUser = new ApplicationUser
                    {
                        UserName = customer.Email,
                        Email = customer.Email,
                        EmailConfirmed = true,
                        FirstName = customer.FirstName,
                        LastName = customer.LastName,
                        PhoneNumber = customer.Phone,
                        CreatedAt = DateTime.Now
                    };

                    var result = await userManager.CreateAsync(customerUser, "Customer@123");
                    if (result.Succeeded)
                    {
                        await userManager.AddToRoleAsync(customerUser, "Customer");
                    }
                }
            }

            // Create Driver Users
            var drivers = new[]
            {
                new { Email = "driver1@nabdalhayy.com", FirstName = "كريم", LastName = "سالم", Phone = "0503456789" },
                new { Email = "driver2@nabdalhayy.com", FirstName = "يوسف", LastName = "عمر", Phone = "0503456790" }
            };

            foreach (var driver in drivers)
            {
                if (await userManager.FindByEmailAsync(driver.Email) == null)
                {
                    var driverUser = new ApplicationUser
                    {
                        UserName = driver.Email,
                        Email = driver.Email,
                        EmailConfirmed = true,
                        FirstName = driver.FirstName,
                        LastName = driver.LastName,
                        PhoneNumber = driver.Phone,
                        CreatedAt = DateTime.Now
                    };

                    var result = await userManager.CreateAsync(driverUser, "Driver@123");
                    if (result.Succeeded)
                    {
                        await userManager.AddToRoleAsync(driverUser, "Driver");
                    }
                }
            }
        }

        private static async Task SeedCategoriesAsync(ApplicationDbContext context)
        {
            var categories = new[]
            {
                new Category { Name = "المأكولات", Description = "مطاعم ومأكولات متنوعة", IsActive = true },
                new Category { Name = "المشروبات", Description = "مشروبات ساخنة وباردة", IsActive = true },
                new Category { Name = "البقالة", Description = "مواد غذائية وأساسيات المنزل", IsActive = true },
                new Category { Name = "الأدوية", Description = "صيدليات وأدوية", IsActive = true },
                new Category { Name = "الحلويات", Description = "حلويات ومعجنات", IsActive = true }
            };

            context.Categories.AddRange(categories);
            await context.SaveChangesAsync();
        }

        private static async Task SeedStoreCategoriesAsync(ApplicationDbContext context)
        {
            var storeCategories = new[]
            {
                new StoreCategory { Name = "Restaurants", NameArabic = "مطاعم", Description = "مطاعم ومأكولات متنوعة", IconUrl = "/images/categories/restaurant.png", ColorCode = "#ff6b6b", IsActive = true, SortOrder = 1 },
                new StoreCategory { Name = "Groceries", NameArabic = "بقالة", Description = "مواد غذائية وأساسيات المنزل", IconUrl = "/images/categories/grocery.png", ColorCode = "#4ecdc4", IsActive = true, SortOrder = 2 },
                new StoreCategory { Name = "Pharmacies", NameArabic = "صيدليات", Description = "صيدليات وأدوية", IconUrl = "/images/categories/pharmacy.png", ColorCode = "#45b7d1", IsActive = true, SortOrder = 3 },
                new StoreCategory { Name = "Bakeries", NameArabic = "مخابز", Description = "مخابز وحلويات", IconUrl = "/images/categories/bakery.png", ColorCode = "#f39c12", IsActive = true, SortOrder = 4 },
                new StoreCategory { Name = "Beverages", NameArabic = "مشروبات", Description = "مشروبات ساخنة وباردة", IconUrl = "/images/categories/beverages.png", ColorCode = "#e74c3c", IsActive = true, SortOrder = 5 },
                new StoreCategory { Name = "Electronics", NameArabic = "إلكترونيات", Description = "أجهزة إلكترونية وملحقات", IconUrl = "/images/categories/electronics.png", ColorCode = "#9b59b6", IsActive = true, SortOrder = 6 }
            };

            context.StoreCategories.AddRange(storeCategories);
            await context.SaveChangesAsync();
        }

        private static async Task SeedProductCategoriesAsync(ApplicationDbContext context)
        {
            // Check if product categories already exist
            if (await context.ProductCategories.AnyAsync())
                return;

            var productCategories = new[]
            {
                new ProductCategory { Name = "Main Courses", NameArabic = "الأطباق الرئيسية", Description = "الأطباق الرئيسية المتنوعة", IconUrl = "/images/product-categories/main-courses.png", ColorCode = "#ff6b6b", IsActive = true, SortOrder = 1 },
                new ProductCategory { Name = "Appetizers", NameArabic = "المقبلات", Description = " المقبلات الشهية", IconUrl = "/images/product-categories/appetizers.png", ColorCode = "#4ecdc4", IsActive = true, SortOrder = 2 },
                new ProductCategory { Name = "Desserts", NameArabic = "الحلويات", Description = "الحلويات والمخبوزات", IconUrl = "/images/product-categories/desserts.png", ColorCode = "#f39c12", IsActive = true, SortOrder = 3 },
                new ProductCategory { Name = "Drinks", NameArabic = "المشروبات", Description = "المشروبات الساخنة والباردة", IconUrl = "/images/product-categories/drinks.png", ColorCode = "#45b7d1", IsActive = true, SortOrder = 4 },
                new ProductCategory { Name = "Groceries", NameArabic = "البقالة", Description = "المواد الغذائية والأساسيات", IconUrl = "/images/product-categories/groceries.png", ColorCode = "#9b59b6", IsActive = true, SortOrder = 5 },
                new ProductCategory { Name = "Pharmacy", NameArabic = "الأدوية", Description = "الأدوية والمنتجات الصحية", IconUrl = "/images/product-categories/pharmacy.png", ColorCode = "#e74c3c", IsActive = true, SortOrder = 6 }
            };

            context.ProductCategories.AddRange(productCategories);
            await context.SaveChangesAsync();
        }

        private static async Task SeedStoresAsync(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            var storeOwner1 = await userManager.FindByEmailAsync("store1@nabdalhayy.com");
            var storeOwner2 = await userManager.FindByEmailAsync("store2@nabdalhayy.com");
            var storeOwner3 = await userManager.FindByEmailAsync("store3@nabdalhayy.com");

            var stores = new[]
            {
                new Store
                {
                    Name = "مطعم الأصالة",
                    Description = "مأكولات عربية أصيلة وشعبية",
                    Address = "الرياض، حي العليا، شارع الملك فهد",
                    PhoneNumber = "0112345678",
                    Email = "info@asala-restaurant.com",
                    Latitude = 24.6877,
                    Longitude = 46.7219,
                    IsActive = true,
                    OwnerId = storeOwner1?.Id,
                    OpeningTime = new TimeSpan(8, 0, 0),
                    ClosingTime = new TimeSpan(23, 0, 0),
                    DeliveryRadius = 5.0,
                    MinimumOrderAmount = 25.0m,
                    DeliveryFee = 10.0m,
                    PreparationTime = 30
                },
                new Store
                {
                    Name = "بقالة النور",
                    Description = "جميع احتياجاتك اليومية متوفرة لدينا",
                    Address = "الرياض، حي الملز، شارع الأمير عبدالله",
                    PhoneNumber = "0112345679",
                    Email = "info@noor-grocery.com",
                    Latitude = 24.6408,
                    Longitude = 46.7728,
                    IsActive = true,
                    OwnerId = storeOwner2?.Id,
                    OpeningTime = new TimeSpan(6, 0, 0),
                    ClosingTime = new TimeSpan(23, 59, 59),
                    DeliveryRadius = 8.0,
                    MinimumOrderAmount = 50.0m,
                    DeliveryFee = 15.0m,
                    PreparationTime = 45
                },
                new Store
                {
                    Name = "حلويات الوردة",
                    Description = "أشهى الحلويات العربية والغربية",
                    Address = "الرياض، حي الروضة، طريق الملك خالد",
                    PhoneNumber = "0112345680",
                    Email = "info@warda-sweets.com",
                    Latitude = 24.7136,
                    Longitude = 46.6753,
                    IsActive = true,
                    OwnerId = storeOwner3?.Id,
                    OpeningTime = new TimeSpan(9, 0, 0),
                    ClosingTime = new TimeSpan(22, 0, 0),
                    DeliveryRadius = 6.0,
                    MinimumOrderAmount = 30.0m,
                    DeliveryFee = 12.0m,
                    PreparationTime = 25
                }
            };

            context.Stores.AddRange(stores);
            await context.SaveChangesAsync();
        }

        private static async Task SeedProductsAsync(ApplicationDbContext context)
        {
            var categories = await context.Categories.ToListAsync();
            var stores = await context.Stores.ToListAsync();

            var products = new List<Product>();

            // Store 1 - مطعم الأصالة (Restaurant)
            var store1 = stores.FirstOrDefault(s => s.Name == "مطعم الأصالة");
            var foodCategory = categories.FirstOrDefault(c => c.Name == "المأكولات");
            var drinkCategory = categories.FirstOrDefault(c => c.Name == "المشروبات");

            if (store1 != null && foodCategory != null)
            {
                products.AddRange(new[]
                {
                    new Product
                    {
                        Name = "كبسة لحم",
                        Description = "كبسة لحم بالطريقة التقليدية مع الأرز البسمتي",
                        CategoryId = foodCategory.Id,
                        ImageUrl = "/images/products/kabsa-meat.jpg",
                        IsActive = true
                    },
                    new Product
                    {
                        Name = "مندي دجاج",
                        Description = "دجاج مندي مدخن مع أرز بسمتي معطر",
                        CategoryId = foodCategory.Id,
                        ImageUrl = "/images/products/mandi-chicken.jpg",
                        IsActive = true
                    },
                    new Product
                    {
                        Name = "مشاوي مشكلة",
                        Description = "تشكيلة من اللحوم المشوية",
                        CategoryId = foodCategory.Id,
                        ImageUrl = "/images/products/mixed-grill.jpg",
                        IsActive = true
                    }
                });

                if (drinkCategory != null)
                {
                    products.AddRange(new[]
                    {
                        new Product
                        {
                            Name = "عصير برتقال طازج",
                            Description = "عصير برتقال طبيعي 100%",
                            CategoryId = drinkCategory.Id,
                            ImageUrl = "/images/products/orange-juice.jpg",
                            IsActive = true
                        },
                        new Product
                        {
                            Name = "شاي كرك",
                            Description = "شاي بالحليب والهيل",
                            CategoryId = drinkCategory.Id,
                            ImageUrl = "/images/products/karak-tea.jpg",
                            IsActive = true
                        }
                    });
                }
            }

            // Store 2 - بقالة النور (Grocery)
            var store2 = stores.FirstOrDefault(s => s.Name == "بقالة النور");
            var groceryCategory = categories.FirstOrDefault(c => c.Name == "البقالة");

            if (store2 != null && groceryCategory != null)
            {
                products.AddRange(new[]
                {
                    new Product
                    {
                        Name = "أرز بسمتي",
                        Description = "أرز بسمتي هندي فاخر - 5 كيلو",
                        CategoryId = groceryCategory.Id,
                        ImageUrl = "/images/products/basmati-rice.jpg",
                        IsActive = true
                    },
                    new Product
                    {
                        Name = "زيت زيتون",
                        Description = "زيت زيتون بكر ممتاز - 500 مل",
                        CategoryId = groceryCategory.Id,
                        ImageUrl = "/images/products/olive-oil.jpg",
                        IsActive = true
                    },
                    new Product
                    {
                        Name = "حليب طازج",
                        Description = "حليب طازج كامل الدسم - 1 لتر",
                        CategoryId = groceryCategory.Id,
                        ImageUrl = "/images/products/fresh-milk.jpg",
                        IsActive = true
                    },
                    new Product
                    {
                        Name = "خبز عربي",
                        Description = "خبز عربي طازج - 10 أرغفة",
                        CategoryId = groceryCategory.Id,
                        ImageUrl = "/images/products/arabic-bread.jpg",
                        IsActive = true
                    }
                });
            }

            // Store 3 - حلويات الوردة (Sweets)
            var store3 = stores.FirstOrDefault(s => s.Name == "حلويات الوردة");
            var sweetsCategory = categories.FirstOrDefault(c => c.Name == "الحلويات");

            if (store3 != null && sweetsCategory != null)
            {
                products.AddRange(new[]
                {
                    new Product
                    {
                        Name = "بقلاوة",
                        Description = "بقلاوة بالفستق الحلبي - 1 كيلو",
                        CategoryId = sweetsCategory.Id,
                        ImageUrl = "/images/products/baklava.jpg",
                        IsActive = true
                    },
                    new Product
                    {
                        Name = "معمول",
                        Description = "معمول بالتمر والجوز - 12 قطعة",
                        CategoryId = sweetsCategory.Id,
                        ImageUrl = "/images/products/maamoul.jpg",
                        IsActive = true
                    },
                    new Product
                    {
                        Name = "كنافة نابلسية",
                        Description = "كنافة بالجبن النابلسي - 1 كيلو",
                        CategoryId = sweetsCategory.Id,
                        ImageUrl = "/images/products/kunafa.jpg",
                        IsActive = true
                    }
                });
            }

            // Create StoreProduct relationships with prices
            var productPrices = new Dictionary<string, decimal>
            {
                {"كبسة لحم", 45.00m}, {"مندي دجاج", 35.00m}, {"مشاوي مشكلة", 55.00m},
                {"عصير برتقال طازج", 8.00m}, {"شاي كرك", 5.00m},
                {"أرز بسمتي", 25.00m}, {"زيت زيتون", 35.00m}, {"حليب طازج", 6.00m}, {"خبز عربي", 3.00m},
                {"بقلاوة", 40.00m}, {"معمول", 20.00m}, {"كنافة نابلسية", 35.00m}
            };

            foreach (var product in products)
            {
                var store = product.Name.Contains("كبسة") || product.Name.Contains("مندي") || 
                           product.Name.Contains("مشاوي") || product.Name.Contains("عصير") || 
                           product.Name.Contains("شاي") ? store1 :
                           product.Name.Contains("أرز") || product.Name.Contains("زيت") || 
                           product.Name.Contains("حليب") || product.Name.Contains("خبز") ? store2 : store3;

                if (store != null && productPrices.ContainsKey(product.Name))
                {
                    context.StoreProducts.Add(new StoreProduct
                    {
                        Product = product,
                        StoreId = store.Id,
                        Price = productPrices[product.Name],
                        StockQuantity = new Random().Next(10, 100),
                        IsAvailable = true
                    });
                }
            }

            context.Products.AddRange(products);
            await context.SaveChangesAsync();
        }

        private static async Task SeedOrdersAsync(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            var customers = await userManager.GetUsersInRoleAsync("Customer");
            var drivers = await userManager.GetUsersInRoleAsync("Driver");
            var stores = await context.Stores.Include(s => s.StoreProducts).ThenInclude(sp => sp.Product).ToListAsync();

            if (!customers.Any() || !stores.Any()) return;

            var random = new Random();
            var orders = new List<Order>();

            // Create sample orders
            for (int i = 0; i < 15; i++)
            {
                var customer = customers[random.Next(customers.Count)];
                var store = stores[random.Next(stores.Count)];
                var driver = drivers.Any() ? drivers[random.Next(drivers.Count)] : null;

                var orderDate = DateTime.Now.AddDays(-random.Next(0, 30));
                var status = (OrderStatus)random.Next(0, 7);

                var order = new Order
                {
                    CustomerId = customer.Id,
                    DriverId = driver?.Id,
                    OrderDate = orderDate,
                    Status = status,
                    DeliveryAddressId = 1, // Use default address ID
                    Notes = i % 3 == 0 ? "يرجى التوصيل بسرعة" : "",
                    DeliveryFee = store.DeliveryFee,
                    EstimatedDeliveryTime = orderDate.AddMinutes(store.PreparationTime),
                    OrderNumber = $"ORD{DateTime.Now:yyyyMMdd}{i:D4}"
                };

                // Add order items
                var storeProducts = store.StoreProducts.Where(sp => sp.IsAvailable).Take(random.Next(1, 4)).ToList();
                var orderItems = new List<OrderItem>();
                decimal subtotal = 0;

                foreach (var storeProduct in storeProducts)
                {
                    var quantity = random.Next(1, 4);
                    var unitPrice = storeProduct.Price;
                    
                    orderItems.Add(new OrderItem
                    {
                        Order = order,
                        ProductId = storeProduct.Product.Id,
                        StoreProductId = storeProduct.Id,
                        StoreId = storeProduct.StoreId,
                        Quantity = quantity,
                        UnitPrice = unitPrice,
                        TotalPrice = quantity * unitPrice
                    });

                    subtotal += quantity * unitPrice;
                }

                order.TotalAmount = subtotal + order.DeliveryFee;
                order.OrderItems = orderItems;

                orders.Add(order);
            }

            context.Orders.AddRange(orders);
            await context.SaveChangesAsync();
        }
    }
}