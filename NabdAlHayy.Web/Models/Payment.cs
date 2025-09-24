using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NabdAlHayy.Web.Models
{
    public enum PaymentMethod
    {
        CreditCard = 1,
        DebitCard = 2,
        CashOnDelivery = 3,
        DigitalWallet = 4
    }

    public class Payment
    {
        public int Id { get; set; }

        [Required]
        public int OrderId { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        [Required]
        public PaymentMethod Method { get; set; }

        [Required]
        public PaymentStatus Status { get; set; } = PaymentStatus.Pending;

        // Payment gateway details
        public string? TransactionId { get; set; }
        public string? PaymentGateway { get; set; }
        public string? GatewayTransactionId { get; set; }
        public string? GatewayResponse { get; set; }

        public DateTime PaymentDate { get; set; } = DateTime.UtcNow;
        public DateTime? ProcessedAt { get; set; }

        public string Notes { get; set; } = string.Empty;

        // Navigation properties
        public virtual Order Order { get; set; } = null!;
    }
}