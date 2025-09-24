using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NabdAlHayy.Web.Models
{
    public class SystemSetting
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string SiteName { get; set; } = "Nabd Al-Hayy";

        [StringLength(500)]
        public string SiteDescription { get; set; } = "منصة التوصيل المحلي";

        [StringLength(100)]
        public string SupportEmail { get; set; } = "support@nabdalhayy.com";

        [StringLength(20)]
        public string SupportPhone { get; set; } = "+966XXXXXXXXX";

        [StringLength(10)]
        public string Currency { get; set; } = "ريال";

        [Column(TypeName = "decimal(18,2)")]
        public decimal DeliveryFee { get; set; } = 10.00m;

        [Column(TypeName = "decimal(18,2)")]
        public decimal MinimumOrderAmount { get; set; } = 20.00m;

        public bool IsMaintenanceMode { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}