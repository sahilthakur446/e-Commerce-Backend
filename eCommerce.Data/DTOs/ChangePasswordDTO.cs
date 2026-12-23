using System.ComponentModel.DataAnnotations;

namespace eCommerce.Data.DTOs
{
    public class ChangePasswordDTO
    {
        [Required]
        public string OldPassword { get; set; } = string.Empty;

        [Required]
        [MinLength(8, ErrorMessage = "Password must be at least 8 characters long.")]
        [MaxLength(128)]
        public string NewPassword { get; set; } = string.Empty;
    }
}
