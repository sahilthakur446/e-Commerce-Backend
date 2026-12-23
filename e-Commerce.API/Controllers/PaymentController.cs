using e_Commerce.API.Extensions;
using eCommerce.Data.DTOs;
using eCommerce.Data.Repository.Interface;
using eCommerce.Data.Services;
using eCommerce.Utilities.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace e_Commerce.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class PaymentController : ControllerBase
    {
        private readonly IPaymentService _paymentService;
        private readonly IUserCartRepository _cartRepository;
        private readonly PaymentSettings _paymentSettings;

        public PaymentController(
            IPaymentService paymentService,
            IUserCartRepository cartRepository,
            IOptions<PaymentSettings> paymentOptions)
        {
            _paymentService = paymentService;
            _cartRepository = cartRepository;
            _paymentSettings = paymentOptions.Value;
        }

        [HttpPost("initialize")]
        public async Task<IActionResult> Initialize()
        {
            var userId = User.GetUserId();
            var cartTotal = await _cartRepository.GetUserCartTotalAsync(userId);
            if (cartTotal <= 0)
            {
                throw new BadRequestException("Cannot initialize payment for an empty cart.");
            }

            var rawReceipt = $"user_{userId}_{Guid.NewGuid():N}";
            var receipt = rawReceipt[..Math.Min(40, rawReceipt.Length)];
            var orderId = await _paymentService.CreateOrderAsync(cartTotal, receipt);

            var publicKeyId = !string.IsNullOrWhiteSpace(_paymentSettings.PublishableKey)
                ? _paymentSettings.PublishableKey
                : _paymentSettings.EffectiveKeyId;

            return Ok(new
            {
                orderId,
                amount = cartTotal,
                currency = "INR",
                keyId = publicKeyId
            });
        }

        [HttpPost("confirm")]
        public async Task<IActionResult> ConfirmPayment([FromBody] ConfirmPaymentPayload payload)
        {
            if (!_paymentService.VerifySignature(payload.RazorpayOrderId, payload.RazorpayPaymentId, payload.RazorpaySignature))
            {
                throw new BadRequestException("Invalid payment signature.");
            }

            var userId = User.GetUserId();
            var cartTotal = await _cartRepository.GetUserCartTotalAsync(userId);
            if (cartTotal <= 0)
            {
                throw new BadRequestException("Cannot confirm payment for an empty cart.");
            }

            var status = await _paymentService.CapturePaymentAsync(payload.RazorpayPaymentId, cartTotal);
            return Ok(new { paymentStatus = status });
        }

        [HttpGet("GetPaymentStatus/{paymentId}")]
        public async Task<IActionResult> GetPaymentStatus(string paymentId)
        {
            var status = await _paymentService.GetPaymentStatusAsync(paymentId);
            return Ok(new { paymentStatus = status });
        }
    }
}
