using System.ComponentModel.DataAnnotations;

namespace eCommerce.Data.DTOs
{
    public class OrderDetailsDTO
    {
        public int UserOrderId { get; set; }
        public string PaymentId { get; set; } = string.Empty;
        public decimal TotalAmount { get; set; }
        public int UserAddressId { get; set; }
        public DateTime OrderDate { get; set; }
        public string Status { get; set; } = string.Empty;
        public List<OrderItemDetailsDTO> OrderItems { get; set; } = [];
    }

    public class AdminOrderDetailsDTO
    {
        public int UserOrderId { get; set; }
        public int UserId { get; set; }
        public string PaymentId { get; set; } = string.Empty;
        public string PaymentStatus { get; set; } = string.Empty;
        public decimal TotalAmount { get; set; }
        public int UserAddressId { get; set; }
        public DateTime OrderDate { get; set; }
        public string Status { get; set; } = string.Empty;
        public List<OrderItemDetailsDTO> OrderItems { get; set; } = [];
    }

    public class OrderItemDetailsDTO
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string BrandName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal Price { get; set; }
        public string ImagePath { get; set; } = string.Empty;
    }

    public class AddUserOrderDTO
    {
        [Required]
        [MaxLength(100)]
        public string PaymentId { get; set; } = string.Empty;

        [Range(1, int.MaxValue)]
        public int UserAddressId { get; set; }
    }
}
