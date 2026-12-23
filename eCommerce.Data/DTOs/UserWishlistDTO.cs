using System.ComponentModel.DataAnnotations;

namespace eCommerce.Data.DTOs
{
    public class GetUserWishlistDTO
    {
        public int UserWishlistId { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int StockQuantity { get; set; }
        public string ImagePath { get; set; } = string.Empty;
        public string BrandName { get; set; } = string.Empty;
        public int UserId { get; set; }
    }

    public class AddUserWishlistDTO
    {
        [Range(1, int.MaxValue)]
        public int ProductId { get; set; }
        public int UserId { get; set; }
    }
}
