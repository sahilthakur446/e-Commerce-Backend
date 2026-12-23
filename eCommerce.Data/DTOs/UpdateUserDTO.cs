using System.ComponentModel.DataAnnotations;

namespace eCommerce.Data.DTOs
{
    public class UpdateUserDTO
    {
        [MaxLength(100)]
        public string? FirstName { get; set; }

        [MaxLength(100)]
        public string? LastName { get; set; }

        public string? Gender { get; set; }

        [EmailAddress]
        [MaxLength(256)]
        public string? Email { get; set; }
    }
}
