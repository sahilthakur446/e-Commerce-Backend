using System.ComponentModel.DataAnnotations;

namespace eCommerce.Data.DTOs
{
    public class ConfirmPaymentPayload
    {
        [Required]
        public string RazorpayPaymentId { get; set; } = string.Empty;

        [Required]
        public string RazorpayOrderId { get; set; } = string.Empty;

        [Required]
        public string RazorpaySignature { get; set; } = string.Empty;
    }
}
