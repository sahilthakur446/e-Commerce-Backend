using System.ComponentModel.DataAnnotations;

namespace eCommerce.Data.Models
{
    public class UserRole
    {
        [Key]
        public int RoleId { get; set; }

        [Required]
        [MaxLength(50)]
        public string RoleName { get; set; } = string.Empty;
    }
}
