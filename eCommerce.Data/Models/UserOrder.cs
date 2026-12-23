using eCommerce.Utilities.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace eCommerce.Data.Models
{
    public class UserOrder
    {
        [Key]
        public int UserOrderId { get; set; }

        [ForeignKey("User")]
        public int UserId { get; set; }
        public User User { get; set; } = null!;

        public List<UserOrderItem> UserOrderItems { get; set; } = [];

        [Required]
        [MaxLength(100)]
        public string PaymentId { get; set; } = string.Empty;

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalAmount { get; set; }

        [ForeignKey("UserAddress")]
        public int UserAddressId { get; set; }
        public UserAddress UserAddress { get; set; } = null!;

        public DateTime OrderDate { get; set; } = DateTime.UtcNow;

        public OrderStatus Status { get; set; } = OrderStatus.Pending;
    }
}
