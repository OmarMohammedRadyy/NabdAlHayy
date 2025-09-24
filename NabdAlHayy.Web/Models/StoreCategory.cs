using System.ComponentModel.DataAnnotations;

namespace NabdAlHayy.Web.Models
{
    public class StoreCategory
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string NameArabic { get; set; } = string.Empty;

        [MaxLength(500)]
        public string Description { get; set; } = string.Empty;

        public string IconUrl { get; set; } = string.Empty;
        public string ColorCode { get; set; } = "#000000";

        public bool IsActive { get; set; } = true;
        public int SortOrder { get; set; } = 0;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        public virtual ICollection<Store> Stores { get; set; } = new List<Store>();
    }
}