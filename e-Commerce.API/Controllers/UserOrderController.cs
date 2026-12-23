using e_Commerce.API.Extensions;
using eCommerce.Data.DTOs;
using eCommerce.Data.Repository.Interface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace e_Commerce.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UserOrderController : ControllerBase
    {
        private readonly IUserOrderRepository _userOrderRepo;

        public UserOrderController(IUserOrderRepository userOrderRepo)
        {
            _userOrderRepo = userOrderRepo;
        }

        [Authorize]
        [HttpGet("GetUserOrders/{userId:int}")]
        public async Task<IActionResult> Get(int userId)
        {
            User.EnsureOwnerOrAdmin(userId);
            var userOrders = await _userOrderRepo.GetUserOrderAsync(userId);
            return Ok(userOrders);
        }

        [Authorize(Roles = "Admin")]
        [HttpGet("GetUserOrderListWithPaymentStatus")]
        public async Task<IActionResult> GetUserOrderListWithPaymentStatus()
        {
            var userOrdersList = await _userOrderRepo.GetUserOrderListWithPaymentStatusAsync();
            return Ok(userOrdersList);
        }

        [Authorize]
        [HttpPost("AddUserOrder/{userId:int}")]
        public async Task<IActionResult> AddUserOrder(int userId, [FromBody] AddUserOrderDTO userOrderDetails)
        {
            User.EnsureOwnerOrAdmin(userId);
            var createdOrder = await _userOrderRepo.AddUserOrderAsync(userId, userOrderDetails);
            return StatusCode(StatusCodes.Status201Created, new
            {
                Message = "Order created successfully.",
                Order = createdOrder
            });
        }

        [Authorize(Roles = "Admin")]
        [HttpPut("ChangeOrderStatus/{orderId:int}")]
        public async Task<IActionResult> ChangeOrderStatus(int orderId, [FromQuery] string orderStatus)
        {
            await _userOrderRepo.ChangeOrderStatus(orderId, orderStatus);
            return Ok(new { Message = "Order status changed successfully." });
        }
    }
}
