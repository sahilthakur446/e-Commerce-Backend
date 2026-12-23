using System.ComponentModel.DataAnnotations;

namespace eCommerce.Data.DTOs
{
    public class BrandDTO
    {
        public int BrandId { get; set; }
        public string? BrandName { get; set; }
        public List<ProductInfoDTO>? ProductDTOs { get; set; }
    }

    public class CreateUpdateBrandDto
    {
        [Required]
        [MaxLength(100)]
        public string BrandName { get; set; } = string.Empty;
    }

    public class BrandSummaryDTO
    {
        public int BrandId { get; set; }
        public string? BrandName { get; set; }
    }

    public class BrandWithProductCount
    {
        public int BrandId { get; set; }
        public string BrandName { get; set; } = string.Empty;
        public int ProductCount { get; set; }
    }
}
