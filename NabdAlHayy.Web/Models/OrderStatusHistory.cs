using System.ComponentModel.DataAnnotations;

namespace NabdAlHayy.Web.Models
{
    public class OrderStatusHistory
    {
        public int Id { get; set; }

        [Required]
        public int OrderId { get; set; }

        [Required]
        public OrderStatus Status { get; set; }

        [Required]
        [MaxLength(200)]
        public string StatusDescription { get; set; } = string.Empty;

        public string? UpdatedByUserId { get; set; }

        [MaxLength(500)]
        public string Notes { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Location when status was updated (useful for delivery tracking)
        public double? Latitude { get; set; }
        public double? Longitude { get; set; }

        // Navigation properties
        public virtual Order Order { get; set; } = null!;
        public virtual ApplicationUser? UpdatedByUser { get; set; }
    }
}