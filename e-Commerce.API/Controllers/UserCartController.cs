using e_Commerce.API.Extensions;
using eCommerce.Data.DTOs;
using eCommerce.Data.Repository.Interface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace e_Commerce.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class UserCartController : ControllerBase
    {
        private readonly IUserCartRepository _userCartRepository;

        public UserCartController(IUserCartRepository userCartRepository)
        {
            _userCartRepository = userCartRepository;
        }

        [HttpGet("GetUserCartProducts/{userId:int}")]
        public async Task<IActionResult> Get(int userId)
        {
            User.EnsureOwnerOrAdmin(userId);
            var cartItems = await _userCartRepository.GetUserCartProducts(userId);
            return Ok(cartItems);
        }

        [HttpGet("GetUserCartCount/{userId:int}")]
        public async Task<IActionResult> GetUserCartCount(int userId)
        {
            User.EnsureOwnerOrAdmin(userId);
            var cartCount = await _userCartRepository.GetUserCartCount(userId);
            return Ok(cartCount);
        }

        [HttpPost("AddProductInCart/{userId:int}")]
        public async Task<IActionResult> AddProductInCart(int userId, [FromBody] AddUserCartDTO cartItem)
        {
            User.EnsureOwnerOrAdmin(userId);
            await _userCartRepository.AddProductInCart(userId, cartItem);
            return Ok(new { Message = "Product added to cart." });
        }

        [HttpPut("UpdateProductInCart/{userCartId:int}")]
        public async Task<IActionResult> UpdateProductInCart(int userCartId, [FromBody] UpdateUserCartDTO quantity)
        {
            await _userCartRepository.UpdateProductQuantityInCart(User.GetUserId(), userCartId, quantity, User.IsAdmin());
            return Ok(new { Message = "Quantity updated." });
        }

        [HttpDelete("RemoveProductInCart/{userCartId:int}")]
        public async Task<IActionResult> RemoveProductInCart(int userCartId)
        {
            await _userCartRepository.RemoveProductFromCart(User.GetUserId(), userCartId, User.IsAdmin());
            return Ok(new { Message = "Product removed successfully." });
        }

        [HttpDelete("RemoveUserCart/{userId:int}")]
        public async Task<IActionResult> RemoveUserCart(int userId)
        {
            User.EnsureOwnerOrAdmin(userId);
            await _userCartRepository.RemoveCart(userId);
            return Ok(new { Message = "Cart removed successfully." });
        }
    }
}
