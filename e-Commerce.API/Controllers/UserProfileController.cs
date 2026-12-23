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
    public class UserProfileController : ControllerBase
    {
        private readonly IUserProfileRepository _userProfileRepo;

        public UserProfileController(IUserProfileRepository userProfileRepo)
        {
            _userProfileRepo = userProfileRepo;
        }

        [HttpGet("GetAddress/{addressId:int}")]
        public async Task<IActionResult> GetAddress(int addressId)
        {
            var address = await _userProfileRepo.GetUserAddress(User.GetUserId(), addressId, User.IsAdmin());
            return Ok(address);
        }

        [HttpGet("GetDefaultUserAddress/{userId:int}")]
        public async Task<IActionResult> GetDefaultUserAddress(int userId)
        {
            User.EnsureOwnerOrAdmin(userId);
            var address = await _userProfileRepo.RetrieveDefaultUserAddress(userId);
            return Ok(address);
        }

        [HttpGet("GetUserAllAddresses/{userId:int}")]
        public async Task<IActionResult> GetUserAllAddresses(int userId)
        {
            User.EnsureOwnerOrAdmin(userId);
            var addresses = await _userProfileRepo.GetUsersAllAddress(userId);
            return Ok(addresses);
        }

        [HttpPost("SaveUserAddress/{userId:int}")]
        public async Task<IActionResult> SaveUserAddress(int userId, [FromBody] AddUserAddressDTO userAddress)
        {
            User.EnsureOwnerOrAdmin(userId);
            await _userProfileRepo.SaveUserAddress(userId, userAddress);
            return StatusCode(StatusCodes.Status201Created, new { Message = "Address saved successfully." });
        }

        [HttpPut("UpdateUserAddress/{addressId:int}")]
        public async Task<IActionResult> UpdateUserAddress(int addressId, [FromBody] UpdateUserAddressDTO userAddress)
        {
            await _userProfileRepo.UpdateUserAddress(User.GetUserId(), addressId, userAddress, User.IsAdmin());
            return Ok(new { Message = "Address updated successfully." });
        }

        [HttpDelete("DeleteUserAddress/{addressId:int}")]
        public async Task<IActionResult> DeleteUserAddress(int addressId)
        {
            await _userProfileRepo.DeleteAddress(User.GetUserId(), addressId, User.IsAdmin());
            return Ok(new { Message = "Address deleted successfully." });
        }

        [HttpPut("SetDefaultAddress/{addressId:int}")]
        public async Task<IActionResult> SetDefaultAddress(int addressId)
        {
            await _userProfileRepo.SetDefaultAddress(User.GetUserId(), addressId, User.IsAdmin());
            return Ok(new { Message = "Address set to default successfully." });
        }

        [HttpGet("GetUserAllWishlistProducts/{userId:int}")]
        public async Task<IActionResult> GetUserAllWishlistProducts(int userId)
        {
            User.EnsureOwnerOrAdmin(userId);
            var wishlistItems = await _userProfileRepo.GetUserAllWishlistProducts(userId);
            return Ok(wishlistItems);
        }

        [HttpPost("AddToWishlist/{userId:int}")]
        public async Task<IActionResult> AddToWishlist(int userId, [FromBody] AddUserWishlistDTO wishlistItem)
        {
            User.EnsureOwnerOrAdmin(userId);
            await _userProfileRepo.AddToWishlist(userId, wishlistItem);
            return StatusCode(StatusCodes.Status201Created, new { Message = "Added to wishlist." });
        }

        [HttpDelete("RemoveWishlistItem/{wishlistId:int}")]
        public async Task<IActionResult> RemoveWishlistItem(int wishlistId)
        {
            await _userProfileRepo.DeleteWishlistItem(User.GetUserId(), wishlistId, User.IsAdmin());
            return Ok(new { Message = "Removed successfully." });
        }
    }
}
