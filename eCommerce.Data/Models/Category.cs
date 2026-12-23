using System.ComponentModel.DataAnnotations;
using eCommerce.Utilities.Enums;

namespace eCommerce.Data.Models
{
    public class Category
    {
        [Key]
        public int CategoryId { get; set; }

        [Required]
        [MaxLength(100)]
        public string CategoryName { get; set; } = string.Empty;

        [EnumDataType(typeof(GenderApplicability))]
        public GenderApplicability CategoryTargetGender { get; set; }

        public List<Product> products { get; set; } = [];
    }
}
