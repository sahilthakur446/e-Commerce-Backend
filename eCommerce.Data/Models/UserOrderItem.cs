using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace eCommerce.Data.Models
{
    public class UserOrderItem
    {
        [Key]
        public int UserOrderItemId { get; set; }

        [ForeignKey("UserOrder")]
        public int UserOrderId { get; set; }
        public UserOrder UserOrder { get; set; } = null!;

        [ForeignKey("Product")]
        public int ProductId { get; set; }
        public Product Product { get; set; } = null!;

        [Range(1, int.MaxValue)]
        public int Quantity { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Price { get; set; }
    }
}
