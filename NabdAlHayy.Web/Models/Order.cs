using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NabdAlHayy.Web.Models
{
    public enum OrderStatus
    {
        Pending = 1,
        Confirmed = 2,
        Preparing = 3,
        ReadyForPickup = 4,
        OutForDelivery = 5,
        Delivered = 6,
        Cancelled = 7,
        Refunded = 8
    }

    public enum PaymentStatus
    {
        Pending = 1,
        Paid = 2,
        Failed = 3,
        Refunded = 4,
        CashOnDelivery = 5
    }

    public class Order
    {
        public int Id { get; set; }

        [Required]
        public string OrderNumber { get; set; } = string.Empty;

        [Required]
        public string CustomerId { get; set; } = string.Empty;

        [Required]
        public int DeliveryAddressId { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalAmount { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal DeliveryFee { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal DiscountAmount { get; set; } = 0;

        [Column(TypeName = "decimal(18,2)")]
        public decimal TaxAmount { get; set; } = 0;

        [Required]
        public OrderStatus Status { get; set; } = OrderStatus.Pending;

        [Required]
        public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Pending;

        public string? DriverId { get; set; }

        public DateTime OrderDate { get; set; } = DateTime.UtcNow;
        public DateTime CreatedAt => OrderDate; // Alias for compatibility
        public DateTime? EstimatedDeliveryTime { get; set; }
        public DateTime? ActualDeliveryTime { get; set; }
        public DateTime? DeliveredAt { get; set; }

        public string Notes { get; set; } = string.Empty;
        public string CancelReason { get; set; } = string.Empty;

        // Coupon/Discount code
        public string? CouponCode { get; set; }

        // Store ID computed property from order items
        [NotMapped]
        public int? StoreId => OrderItems.FirstOrDefault()?.StoreProduct?.StoreId;

        // Store navigation property
        [NotMapped]
        public Store? Store => OrderItems.FirstOrDefault()?.StoreProduct?.Store;

        // Navigation properties
        public virtual ApplicationUser Customer { get; set; } = null!;
        public virtual Address DeliveryAddress { get; set; } = null!;
        public virtual ApplicationUser? Driver { get; set; }
        public virtual ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
        public virtual ICollection<Payment> Payments { get; set; } = new List<Payment>();
        public virtual ICollection<OrderStatusHistory> StatusHistory { get; set; } = new List<OrderStatusHistory>();
    }
}