using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace eCommerce.Data.DTOs
{
    public class AddProductDTO
    {
        [Required]
        [MaxLength(200)]
        public string ProductName { get; set; } = string.Empty;

        [MaxLength(2000)]
        public string ProductDescription { get; set; } = string.Empty;

        [Required]
        public string TargetGender { get; set; } = string.Empty;

        [Range(typeof(decimal), "0.01", "10000000", ErrorMessage = "Price must be greater than 0.")]
        public decimal Price { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "Stock quantity cannot be negative.")]
        public int StockQuantity { get; set; }

        public IFormFile? Image { get; set; }

        [Range(1, int.MaxValue)]
        public int CategoryId { get; set; }

        [Range(1, int.MaxValue)]
        public int BrandId { get; set; }
    }

    public class UpdateProductDTO
    {
        [MaxLength(200)]
        public string? ProductName { get; set; }

        [MaxLength(2000)]
        public string? ProductDescription { get; set; }

        public string? TargetGender { get; set; }

        [Range(typeof(decimal), "0.01", "10000000", ErrorMessage = "Price must be greater than 0.")]
        public decimal? Price { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "Stock quantity cannot be negative.")]
        public int? StockQuantity { get; set; }

        public IFormFile? Image { get; set; }

        [Range(1, int.MaxValue)]
        public int? CategoryId { get; set; }

        [Range(1, int.MaxValue)]
        public int? BrandId { get; set; }
    }

    public class ProductInfoDTO
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string ProductDescription { get; set; } = string.Empty;
        public string TargetGender { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int StockQuantity { get; set; }
        public string ImagePath { get; set; } = string.Empty;
        public int CategoryId { get; set; }
        public int BrandId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public string BrandName { get; set; } = string.Empty;
        public bool IsNew { get; set; }
        public int TimesBought { get; set; }
    }

    public class ProductInfoDTOWithPagination
    {
        public List<ProductInfoDTO> ProductList { get; set; } = [];
        public int TotalCount { get; set; }
        public int TotalPages { get; set; }
    }
}