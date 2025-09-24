using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using NabdAlHayy.Web.Data;
using NabdAlHayy.Web.Models;
using NabdAlHayy.Web.ViewModels;

namespace NabdAlHayy.Web.Areas.Admin.Controllers
{
    public class UsersController : BaseAdminController
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<UsersController> _logger;

        public UsersController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            ILogger<UsersController> logger)
        {
            _context = context;
            _userManager = userManager;
            _logger = logger;
        }

        public async Task<IActionResult> Index(string? search, UserType? userType, bool? isActive, int page = 1, int pageSize = 20)
        {
            ViewData["Title"] = "Users Management";
            
            var query = _context.Users.AsQueryable();

            // Apply filters
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(u => u.FirstName.Contains(search) || 
                                        u.LastName.Contains(search) || 
                                        u.Email.Contains(search) ||
                                        u.PhoneNumber.Contains(search));
                ViewData["Search"] = search;
            }

            if (userType.HasValue)
            {
                query = query.Where(u => u.UserType == userType.Value);
                ViewData["UserType"] = userType.Value;
            }

            if (isActive.HasValue)
            {
                query = query.Where(u => u.IsActive == isActive.Value);
                ViewData["IsActive"] = isActive.Value;
            }

            var totalUsers = await query.CountAsync();
            var users = await query
                .OrderByDescending(u => u.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(u => new AdminUserListViewModel
                {
                    Id = u.Id,
                    FirstName = u.FirstName,
                    LastName = u.LastName,
                    Email = u.Email,
                    PhoneNumber = u.PhoneNumber ?? string.Empty,
                    UserType = u.UserType,
                    IsActive = u.IsActive,
                    CreatedAt = u.CreatedAt,
                    LastLoginAt = u.LastLoginAt,
                    OrderCount = _context.Orders.Count(o => o.CustomerId == u.Id)
                })
                .ToListAsync();

            ViewData["Page"] = page;
            ViewData["PageSize"] = pageSize;
            ViewData["TotalPages"] = (int)Math.Ceiling((double)totalUsers / pageSize);
            ViewData["TotalUsers"] = totalUsers;

            return View(users);
        }

        public async Task<IActionResult> Details(string id)
        {
            ViewData["Title"] = "User Details";
            
            var user = await _context.Users
                .Include(u => u.Addresses)
                .FirstOrDefaultAsync(u => u.Id == id);

            if (user == null)
            {
                SetErrorMessage("User not found.");
                return RedirectToAction(nameof(Index));
            }

            // Get user's orders
            var orders = await _context.Orders
                .Where(o => o.CustomerId == id)
                .OrderByDescending(o => o.OrderDate)
                .Take(10)
                .ToListAsync();

            // Get user's store if they are a store owner
            Models.Store? userStore = null;
            if (user.UserType == UserType.StoreOwner)
            {
                userStore = await _context.Stores
                    .FirstOrDefaultAsync(s => s.OwnerId == id);
            }

            ViewBag.Orders = orders;
            ViewBag.UserStore = userStore;

            return View(user);
        }

        [HttpPost]
        public async Task<IActionResult> ToggleActive(string id)
        {
            try
            {
                var user = await _context.Users.FindAsync(id);
                if (user == null)
                {
                    return Json(new { success = false, message = "User not found." });
                }

                user.IsActive = !user.IsActive;
                await _context.SaveChangesAsync();

                _logger.LogInformation($"User {user.Email} active status changed to {user.IsActive} by admin {User.Identity?.Name}");
                
                return Json(new { success = true, isActive = user.IsActive });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error toggling user active status for user ID: {id}");
                return Json(new { success = false, message = "An error occurred while updating user status." });
            }
        }

        [HttpPost]
        public async Task<IActionResult> Delete(string id)
        {
            try
            {
                var user = await _context.Users.FindAsync(id);
                if (user == null)
                {
                    SetErrorMessage("User not found.");
                    return RedirectToAction(nameof(Index));
                }

                // Check if user has orders
                var hasOrders = await _context.Orders.AnyAsync(o => o.CustomerId == id);
                if (hasOrders)
                {
                    SetErrorMessage("Cannot delete user with existing orders. Consider deactivating instead.");
                    return RedirectToAction(nameof(Index));
                }

                // Check if user owns a store
                var hasStore = await _context.Stores.AnyAsync(s => s.OwnerId == id);
                if (hasStore)
                {
                    SetErrorMessage("Cannot delete user who owns a store. Transfer store ownership first.");
                    return RedirectToAction(nameof(Index));
                }

                _context.Users.Remove(user);
                await _context.SaveChangesAsync();

                _logger.LogInformation($"User {user.Email} deleted by admin {User.Identity?.Name}");
                SetSuccessMessage($"User {user.Email} has been deleted successfully.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error deleting user ID: {id}");
                SetErrorMessage("An error occurred while deleting the user.");
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> ExportUsers(string? search, UserType? userType, bool? isActive)
        {
            try
            {
                var query = _context.Users.AsQueryable();

                // Apply same filters as Index
                if (!string.IsNullOrEmpty(search))
                {
                    query = query.Where(u => u.FirstName.Contains(search) || 
                                            u.LastName.Contains(search) || 
                                            u.Email.Contains(search) ||
                                            u.PhoneNumber.Contains(search));
                }

                if (userType.HasValue)
                {
                    query = query.Where(u => u.UserType == userType.Value);
                }

                if (isActive.HasValue)
                {
                    query = query.Where(u => u.IsActive == isActive.Value);
                }

                var users = await query
                    .OrderBy(u => u.LastName)
                    .ThenBy(u => u.FirstName)
                    .ToListAsync();

                // Create CSV content
                var csvContent = "First Name,Last Name,Email,Phone,User Type,Status,Registration Date\n";
                foreach (var user in users)
                {
                    csvContent += $"{user.FirstName},{user.LastName},{user.Email},{user.PhoneNumber},{user.UserType},{(user.IsActive ? "Active" : "Inactive")},{user.CreatedAt:yyyy-MM-dd}\n";
                }

                var bytes = System.Text.Encoding.UTF8.GetBytes(csvContent);
                var fileName = $"users_export_{DateTime.Now:yyyyMMdd_HHmmss}.csv";

                return File(bytes, "text/csv", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error exporting users");
                SetErrorMessage("An error occurred while exporting users.");
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetUserStats()
        {
            try
            {
                var now = DateTime.Now;
                var today = now.Date;
                var thisWeek = today.AddDays(-(int)today.DayOfWeek);
                var thisMonth = new DateTime(today.Year, today.Month, 1);

                var stats = new
                {
                    TotalUsers = await _context.Users.CountAsync(),
                    ActiveUsers = await _context.Users.CountAsync(u => u.IsActive),
                    TodayRegistrations = await _context.Users.CountAsync(u => u.CreatedAt.Date == today),
                    WeekRegistrations = await _context.Users.CountAsync(u => u.CreatedAt >= thisWeek),
                    MonthRegistrations = await _context.Users.CountAsync(u => u.CreatedAt >= thisMonth),
                    UserTypeDistribution = await _context.Users
                        .GroupBy(u => u.UserType)
                        .Select(g => new { UserType = g.Key.ToString(), Count = g.Count() })
                        .ToListAsync()
                };

                return Json(stats);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting user statistics");
                return Json(new { error = "Error loading statistics" });
            }
        }
    }
}