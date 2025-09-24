using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NabdAlHayy.Web.Models
{
    public class Store
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [MaxLength(500)]
        public string Description { get; set; } = string.Empty;

        [Required]
        [MaxLength(300)]
        public string Address { get; set; } = string.Empty;

        [Required]
        public double Latitude { get; set; }

        [Required]
        public double Longitude { get; set; }

        [Phone]
        public string PhoneNumber { get; set; } = string.Empty;

        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        public string ImageUrl { get; set; } = string.Empty;

        public string LogoUrl { get; set; } = string.Empty;

        public string WorkingHours { get; set; } = string.Empty;

        public int PreparationTime { get; set; } = 15;

        [Column(TypeName = "decimal(18,2)")]
        public decimal DeliveryFee { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal MinimumOrderAmount { get; set; }

        public double DeliveryRadius { get; set; } = 5.0;

        public int EstimatedDeliveryTimeMinutes { get; set; } = 30;

        [NotMapped]
        public int EstimatedDeliveryTime => EstimatedDeliveryTimeMinutes;

        public bool IsActive { get; set; } = true;
        public bool IsVerified { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        // Opening hours (simplified - can be extended later)
        public TimeSpan OpeningTime { get; set; }
        public TimeSpan ClosingTime { get; set; }
        public bool IsOpen24Hours { get; set; } = false;

    // Rating calculated from reviews
    [NotMapped]
    public double Rating => Reviews.Any() ? Reviews.Average(r => r.Rating) : 0.0;

        // Foreign key
        [Required]
        public string OwnerId { get; set; } = string.Empty;

        [Required]
        public int CategoryId { get; set; }

        // Navigation properties
        public virtual ApplicationUser Owner { get; set; } = null!;
        public virtual StoreCategory Category { get; set; } = null!;
        public virtual ICollection<StoreProduct> StoreProducts { get; set; } = new List<StoreProduct>();
        public virtual ICollection<Order> Orders { get; set; } = new List<Order>();
        public virtual ICollection<Review> Reviews { get; set; } = new List<Review>();
    }
}