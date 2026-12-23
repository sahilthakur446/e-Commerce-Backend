using System.ComponentModel.DataAnnotations;

namespace eCommerce.Data.DTOs
{
    public class GetUserCartDTO
    {
        public int UserCartId { get; set; }
        public int Quantity { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int StockQuantity { get; set; }
        public string ImagePath { get; set; } = string.Empty;
        public string BrandName { get; set; } = string.Empty;
        public int UserId { get; set; }
    }

    public class AddUserCartDTO
    {
        [Range(1, int.MaxValue)]
        public int ProductId { get; set; }
        public int UserId { get; set; }
    }

    public class UpdateUserCartDTO
    {
        [Range(0, 5, ErrorMessage = "Quantity must be between 0 and 5.")]
        public int Quantity { get; set; }
    }
}
