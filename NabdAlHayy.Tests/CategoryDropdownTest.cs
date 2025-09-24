using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Moq;
using NabdAlHayy.Web.Areas.Store.Controllers;
using NabdAlHayy.Web.Data;
using NabdAlHayy.Web.Models;
using NabdAlHayy.Web.ViewModels;
using System.Security.Claims;
using Xunit;
using System.IO;

namespace NabdAlHayy.Tests
{
    public class CategoryDropdownTest
    {
        [Fact]
        public void CategoryViewModel_HasCorrectProperties()
        {
            // Arrange
            var categoryViewModel = new CategoryViewModel();
            
            // Act & Assert
            Assert.NotNull(categoryViewModel);
            Assert.True(typeof(CategoryViewModel).GetProperty("Id") != null);
            Assert.True(typeof(CategoryViewModel).GetProperty("Name") != null);
            Assert.Equal(typeof(string), typeof(CategoryViewModel).GetProperty("Id").PropertyType);
            Assert.Equal(typeof(string), typeof(CategoryViewModel).GetProperty("Name").PropertyType);
        }
        
        [Fact]
        public void ProductModel_HasCategoryIdProperty()
        {
            // Arrange
            var product = new Product();
            
            // Act & Assert
            Assert.True(typeof(Product).GetProperty("CategoryId") != null);
            Assert.Equal(typeof(int), typeof(Product).GetProperty("CategoryId").PropertyType);
        }
        
        [Fact]
        public void CreateView_HasCategoryDropdown()
        {
            // This test verifies that the Create.cshtml view contains the correct dropdown markup
            // We'll check the view file directly
            
            // Get the current directory (should be the test project directory)
            var currentDir = Directory.GetCurrentDirectory();
            
            // Build path to the web project's view file
            // When running tests, we're in bin/Debug/netX.X/, so we need to go up 3 levels to get to the solution root
            var viewPath = Path.Combine(currentDir, "..", "..", "..", "..", "NabdAlHayy.Web", "Areas", "Store", "Views", "Products", "Create.cshtml");
            
            // Normalize the path
            viewPath = Path.GetFullPath(viewPath);
            
            Assert.True(File.Exists(viewPath), "Create.cshtml view file should exist at: " + viewPath);
            
            var viewContent = File.ReadAllText(viewPath);
            Assert.Contains("asp-for=\"CategoryId\"", viewContent, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("asp-items=\"@(new SelectList(ViewBag.Categories, \"Id\", \"Name\"))\"", viewContent, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("form-select", viewContent, StringComparison.OrdinalIgnoreCase);
        }
    }
}