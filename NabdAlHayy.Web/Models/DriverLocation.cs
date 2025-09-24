using System.ComponentModel.DataAnnotations;

namespace NabdAlHayy.Web.Models
{
    public class DriverLocation
    {
        public int Id { get; set; }

        [Required]
        public string DriverId { get; set; } = string.Empty;

        [Required]
        public double Latitude { get; set; }

        [Required]
        public double Longitude { get; set; }

        public DateTime LocationTime { get; set; } = DateTime.UtcNow;

        public bool IsOnline { get; set; } = false;
        public bool IsAvailable { get; set; } = false;

        // Current order (if any)
        public int? CurrentOrderId { get; set; }

        // Navigation properties
        public virtual ApplicationUser Driver { get; set; } = null!;
        public virtual Order? CurrentOrder { get; set; }
    }
}