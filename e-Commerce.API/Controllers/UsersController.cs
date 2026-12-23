using e_Commerce.API.Extensions;
using eCommerce.Data.DTOs;
using eCommerce.Data.Repository.Interface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace e_Commerce.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UsersController : ControllerBase
    {
        private readonly IAccountRepository _accountRepo;

        public UsersController(IAccountRepository accountRepo)
        {
            _accountRepo = accountRepo;
        }

        [HttpPost("Login")]
        public async Task<IActionResult> Login([FromBody] LoginDTO user)
        {
            var token = await _accountRepo.Login(user);
            if (token is null)
            {
                return Unauthorized(new { Message = "Invalid email or password." });
            }

            return Ok(new
            {
                Message = "Login successful.",
                JwtToken = token
            });
        }

        [HttpPost("Register")]
        public async Task<IActionResult> Register([FromBody] RegisterDTO user)
        {
            await _accountRepo.Register(user);
            return StatusCode(StatusCodes.Status201Created, new { Message = "Signup successful." });
        }

        [Authorize]
        [HttpGet("GetUserInfo/{userId:int}")]
        public async Task<IActionResult> GetUserInfo(int userId)
        {
            User.EnsureOwnerOrAdmin(userId);
            var user = await _accountRepo.GetUserInfo(userId);
            return Ok(user);
        }

        [Authorize]
        [HttpPut("UpdateUserInfo/{userId:int}")]
        public async Task<IActionResult> UpdateUserInfo(int userId, [FromBody] UpdateUserDTO updatedUser)
        {
            User.EnsureOwnerOrAdmin(userId);
            await _accountRepo.EditUserInformation(userId, updatedUser);
            return Ok(new { Message = "User updated successfully." });
        }

        [Authorize]
        [HttpDelete("DeleteUser/{userId:int}")]
        public async Task<IActionResult> DeleteUser(int userId)
        {
            User.EnsureOwnerOrAdmin(userId);
            await _accountRepo.DeleteUser(userId);
            return Ok(new { Message = "Account deleted successfully." });
        }

        [Authorize]
        [HttpPut("ChangePassword/{userId:int}")]
        public async Task<IActionResult> ChangePassword(int userId, [FromBody] ChangePasswordDTO password)
        {
            User.EnsureOwnerOrAdmin(userId);
            await _accountRepo.ChangeUserPassword(userId, password);
            return Ok(new { Message = "Password updated successfully." });
        }
    }
}
