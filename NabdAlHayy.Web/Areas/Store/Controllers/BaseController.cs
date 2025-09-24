using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using NabdAlHayy.Web.Models;
using NabdAlHayy.Web.Data;

namespace NabdAlHayy.Web.Areas.Store.Controllers
{
    [Area("Store")]
    [Authorize(Roles = "StoreOwner")]
    public class BaseController : Controller
    {
        protected readonly UserManager<ApplicationUser> _userManager;

        public BaseController(UserManager<ApplicationUser> userManager)
        {
            _userManager = userManager;
        }

        protected async Task<ApplicationUser> GetCurrentUserAsync()
        {
            return await _userManager.GetUserAsync(User);
        }

        protected async Task<NabdAlHayy.Web.Models.Store?> GetCurrentStoreAsync()
        {
            var user = await GetCurrentUserAsync();
            if (user?.UserType == UserType.StoreOwner)
            {
                // Get store from database - this will be implemented with proper data access
                // For now, return null as placeholder
                return null;
            }
            return null;
        }

        protected void SetSuccessMessage(string message)
        {
            TempData["SuccessMessage"] = message;
        }

        protected void SetErrorMessage(string message)
        {
            TempData["ErrorMessage"] = message;
        }

        protected void SetWarningMessage(string message)
        {
            TempData["WarningMessage"] = message;
        }

        protected void SetInfoMessage(string message)
        {
            TempData["InfoMessage"] = message;
        }
    }
}