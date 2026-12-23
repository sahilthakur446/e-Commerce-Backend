using System.ComponentModel.DataAnnotations;

namespace eCommerce.Data.Models
{
    public class Brand
    {
        [Key]
        public int BrandId { get; set; }

        [Required]
        [MaxLength(100)]
        public string BrandName { get; set; } = string.Empty;

        public virtual List<Product> Products { get; set; } = [];
    }
}
