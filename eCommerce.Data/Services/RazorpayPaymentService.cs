using eCommerce.Utilities.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Razorpay.Api;
using System.Security.Cryptography;
using System.Text;

namespace eCommerce.Data.Services
{
    public class RazorpayPaymentService : IPaymentService
    {
        private readonly PaymentSettings _settings;
        private readonly ILogger<RazorpayPaymentService> _logger;

        public RazorpayPaymentService(IOptions<PaymentSettings> options, ILogger<RazorpayPaymentService> logger)
        {
            _settings = options.Value;
            _logger = logger;
        }

        private RazorpayClient CreateClient()
        {
            if (string.IsNullOrWhiteSpace(_settings.EffectiveKeyId) ||
                string.IsNullOrWhiteSpace(_settings.EffectiveKeySecret))
            {
                throw new InvalidOperationException("Payment gateway credentials are not configured.");
            }

            return new RazorpayClient(_settings.EffectiveKeyId, _settings.EffectiveKeySecret);
        }

        public Task<string> CreateOrderAsync(decimal amountInInr, string receipt)
        {
            if (amountInInr <= 0)
            {
                throw new BadRequestException("Order amount must be greater than zero.");
            }

            var amountInPaise = (long)Math.Round(amountInInr * 100m, MidpointRounding.AwayFromZero);
            var input = new Dictionary<string, object>
            {
                { "amount", amountInPaise },
                { "currency", "INR" },
                { "receipt", receipt },
                { "payment_capture", 1 }
            };

            var client = CreateClient();
            Razorpay.Api.Order order = client.Order.Create(input);
            string orderId = order["id"]?.ToString()
                ?? throw new InvalidOperationException("Payment gateway did not return an order ID.");

            return Task.FromResult(orderId);
        }

        public bool VerifySignature(string razorpayOrderId, string razorpayPaymentId, string razorpaySignature)
        {
            if (string.IsNullOrWhiteSpace(razorpayOrderId) ||
                string.IsNullOrWhiteSpace(razorpayPaymentId) ||
                string.IsNullOrWhiteSpace(razorpaySignature) ||
                string.IsNullOrWhiteSpace(_settings.EffectiveKeySecret))
            {
                return false;
            }

            var payload = $"{razorpayOrderId}|{razorpayPaymentId}";
            var keyBytes = Encoding.UTF8.GetBytes(_settings.EffectiveKeySecret);
            var payloadBytes = Encoding.UTF8.GetBytes(payload);

            using var hmac = new HMACSHA256(keyBytes);
            var expectedSignature = Convert.ToHexString(hmac.ComputeHash(payloadBytes)).ToLowerInvariant();
            var expectedBytes = Encoding.UTF8.GetBytes(expectedSignature);
            var actualBytes = Encoding.UTF8.GetBytes(razorpaySignature.Trim().ToLowerInvariant());

            return expectedBytes.Length == actualBytes.Length &&
                   CryptographicOperations.FixedTimeEquals(expectedBytes, actualBytes);
        }

        public Task<string> CapturePaymentAsync(string paymentId, decimal expectedAmountInInr)
        {
            if (string.IsNullOrWhiteSpace(paymentId))
            {
                throw new BadRequestException("Payment ID is required.");
            }

            var client = CreateClient();
            var payment = client.Payment.Fetch(paymentId);
            var status = payment.Attributes["status"]?.ToString() ?? string.Empty;

            var expectedPaise = (long)Math.Round(expectedAmountInInr * 100m, MidpointRounding.AwayFromZero);
            var paidPaise = Convert.ToInt64(payment.Attributes["amount"]);

            if (paidPaise != expectedPaise)
            {
                throw new BadRequestException("Payment amount does not match the order total.");
            }

            if (string.Equals(status, "captured", StringComparison.OrdinalIgnoreCase))
            {
                return Task.FromResult(status);
            }

            var options = new Dictionary<string, object> { { "amount", paidPaise } };
            Payment paymentCaptured = payment.Capture(options);
            var capturedStatus = paymentCaptured.Attributes["status"]?.ToString() ?? string.Empty;
            return Task.FromResult(capturedStatus);
        }

        public Task<string> GetPaymentStatusAsync(string paymentId)
        {
            if (string.IsNullOrWhiteSpace(paymentId))
            {
                throw new BadRequestException("Payment ID is required.");
            }

            try
            {
                var client = CreateClient();
                var payment = client.Payment.Fetch(paymentId);
                return Task.FromResult(payment.Attributes["status"]?.ToString() ?? "unknown");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to fetch payment status for payment {PaymentId}", paymentId);
                throw new BadRequestException("Unable to retrieve payment status.");
            }
        }

        public Task<PaymentVerificationResult> VerifyCapturedPaymentAsync(string paymentId, decimal expectedAmountInInr)
        {
            if (string.IsNullOrWhiteSpace(paymentId))
            {
                throw new BadRequestException("Payment ID is required.");
            }

            var client = CreateClient();
            var payment = client.Payment.Fetch(paymentId);
            var status = payment.Attributes["status"]?.ToString() ?? string.Empty;
            var paidPaise = Convert.ToInt64(payment.Attributes["amount"]);
            var paidInr = paidPaise / 100m;
            var isCaptured = string.Equals(status, "captured", StringComparison.OrdinalIgnoreCase)
                             && paidInr == Math.Round(expectedAmountInInr, 2, MidpointRounding.AwayFromZero);

            return Task.FromResult(new PaymentVerificationResult(isCaptured, paidInr, status));
        }
    }
}
