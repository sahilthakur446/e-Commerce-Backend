using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using eCommerce.Utilities.Enums;

namespace eCommerce.Data.Models
{
    public class Product
    {
        [Key]
        public int ProductId { get; set; }

        [Required]
        [MaxLength(200)]
        public string ProductName { get; set; } = string.Empty;

        [MaxLength(2000)]
        public string ProductDescription { get; set; } = string.Empty;

        [EnumDataType(typeof(GenderApplicability))]
        public GenderApplicability TargetGender { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Price { get; set; }

        public int StockQuantity { get; set; }

        [MaxLength(500)]
        public string ImagePath { get; set; } = string.Empty;

        public int CategoryId { get; set; }
        public Category Category { get; set; } = null!;

        public int BrandId { get; set; }
        public Brand Brand { get; set; } = null!;

        [NotMapped]
        public bool IsNew => DateAdded >= DateTime.UtcNow.AddDays(-30);

        public DateTime DateAdded { get; set; } = DateTime.UtcNow;

        public int TimesBought { get; set; }

        public virtual ICollection<Review> Reviews { get; set; } = new List<Review>();
    }
}
