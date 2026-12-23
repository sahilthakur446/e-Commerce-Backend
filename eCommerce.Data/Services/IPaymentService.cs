namespace eCommerce.Data.Services
{
    public class PaymentSettings
    {
        public const string SectionName = "PaymentSettings";

        public string KeyId { get; set; } = string.Empty;
        public string KeySecret { get; set; } = string.Empty;
        public string PublishableKey { get; set; } = string.Empty;

        // Backwards compatibility for legacy config key names
        public string SecretKey { get; set; } = string.Empty;
        public string Secret { get; set; } = string.Empty;

        public string EffectiveKeyId => !string.IsNullOrWhiteSpace(KeyId) ? KeyId : SecretKey;
        public string EffectiveKeySecret => !string.IsNullOrWhiteSpace(KeySecret) ? KeySecret : Secret;
    }

    public record PaymentVerificationResult(bool IsCaptured, decimal AmountPaid, string Status);

    public interface IPaymentService
    {
        Task<string> CreateOrderAsync(decimal amountInInr, string receipt);
        bool VerifySignature(string razorpayOrderId, string razorpayPaymentId, string razorpaySignature);
        Task<string> CapturePaymentAsync(string paymentId, decimal expectedAmountInInr);
        Task<string> GetPaymentStatusAsync(string paymentId);
        Task<PaymentVerificationResult> VerifyCapturedPaymentAsync(string paymentId, decimal expectedAmountInInr);
    }
}
