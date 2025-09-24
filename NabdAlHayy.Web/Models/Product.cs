using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NabdAlHayy.Web.Models
{
    public class Product
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [MaxLength(200)]
        public string NameArabic { get; set; } = string.Empty;

        [Required]
        [MaxLength(1000)]
        public string Description { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string DescriptionArabic { get; set; } = string.Empty;

        public string ImageUrl { get; set; } = string.Empty;
        public string Brand { get; set; } = string.Empty;
        public string Barcode { get; set; } = string.Empty;

        [Required]
        public int CategoryId { get; set; }

        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        // Nutritional information (optional)
        public int? Calories { get; set; }
        public string Ingredients { get; set; } = string.Empty;
        public string AllergenInfo { get; set; } = string.Empty;

        // Navigation properties
        public virtual ProductCategory Category { get; set; } = null!;
        public virtual ICollection<StoreProduct> StoreProducts { get; set; } = new List<StoreProduct>();
        public virtual ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
    }
}