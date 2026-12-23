using System.ComponentModel.DataAnnotations;

namespace eCommerce.Data.DTOs
{
    public class CategoryDTO
    {
        public int CategoryId { get; set; }
        public string? CategoryName { get; set; }
        public string? TargetGender { get; set; }
        public List<ProductInfoDTO>? ProductDTOs { get; set; }
    }

    public class AddCategoryDTO
    {
        [Required]
        [MaxLength(100)]
        public string CategoryName { get; set; } = string.Empty;

        [Required]
        public string TargetGender { get; set; } = string.Empty;
    }

    public class UpdateCategoryDTO
    {
        [MaxLength(100)]
        public string? CategoryName { get; set; }
        public string? TargetGender { get; set; }
    }

    public class CategorySummaryDTO
    {
        public int CategoryId { get; set; }
        public string? CategoryName { get; set; }
    }

    public class CategoryWithProductCount
    {
        public int CategoryId { get; set; }
        public string? CategoryName { get; set; }
        public string? TargetGender { get; set; }
        public int ProductCount { get; set; }
    }
}
