using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Moq;
using NabdAlHayy.Web.Areas.Store.Controllers;
using NabdAlHayy.Web.Data;
using NabdAlHayy.Web.Models;
using NabdAlHayy.Web.ViewModels;
using System.Security.Claims;
using Xunit;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Http;

namespace NabdAlHayy.Tests
{
    public class ProductsControllerTest
    {
        [Fact]
        public void CategoryViewModel_HasCorrectProperties_ForDropdown()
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
        public void ProductModel_HasCategoryIdProperty_ForDropdown()
        {
            // Arrange
            var product = new Product();
            
            // Act & Assert
            Assert.True(typeof(Product).GetProperty("CategoryId") != null);
            Assert.Equal(typeof(int), typeof(Product).GetProperty("CategoryId").PropertyType);
        }
    }
}