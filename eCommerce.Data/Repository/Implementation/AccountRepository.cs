using eCommerce.Data.Data;
using eCommerce.Data.DTOs;
using eCommerce.Data.Models;
using eCommerce.Data.Repository.Interface;
using eCommerce.Utilities;
using eCommerce.Utilities.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace eCommerce.Data.Repository.Implementation
{
    public class AccountRepository : IAccountRepository
    {
        private readonly ApplicationDbContext _context;
        private readonly IConfiguration _config;

        public AccountRepository(ApplicationDbContext context, IConfiguration config)
        {
            _context = context;
            _config = config;
        }

        private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

        public async Task<string?> Login(LoginDTO user)
        {
            if (user is null || string.IsNullOrWhiteSpace(user.Email) || string.IsNullOrWhiteSpace(user.Password))
            {
                return null;
            }

            var normalizedEmail = NormalizeEmail(user.Email);
            var existingUser = await _context.Users
                .Include(u => u.UserRole)
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Email == normalizedEmail);

            if (existingUser is null || !VerifyPassword(user.Password, existingUser.Password))
            {
                return null;
            }

            return GenerateJwtToken(existingUser);
        }

        public async Task<bool> Register(RegisterDTO user)
        {
            if (user is null)
            {
                throw new BadRequestException("Registration data is required.");
            }

            if (user.Password != user.ConfirmPassword)
            {
                throw new BadRequestException("Password and confirm password do not match.");
            }

            var normalizedEmail = NormalizeEmail(user.Email);
            if (await CheckIfEmailExistsAsync(normalizedEmail))
            {
                throw new ConflictException("An account with this email already exists.");
            }

            var normalRole = await _context.UserRoles.FirstOrDefaultAsync(r => r.RoleName == "User")
                ?? throw new InvalidOperationException("Default 'User' role is missing from the database.");

            var newUser = new User
            {
                FirstName = user.FirstName.Trim(),
                LastName = user.LastName.Trim(),
                Gender = GenderConverter.GetUserGender(user.Gender),
                Email = normalizedEmail,
                Password = HashPassword(user.Password),
                UserRoleId = normalRole.RoleId
            };

            await _context.Users.AddAsync(newUser);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> CheckIfEmailExistsAsync(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return false;
            }

            var normalizedEmail = NormalizeEmail(email);
            return await _context.Users.AnyAsync(u => u.Email == normalizedEmail);
        }

        public async Task<UpdateUserDTO> GetUserInfo(int userId)
        {
            var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.UserId == userId)
                ?? throw new NotFoundException("User not found.");

            return new UpdateUserDTO
            {
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email,
                Gender = GenderConverter.GetUserGenderString(user.Gender)
            };
        }

        public async Task<bool> EditUserInformation(int userId, UpdateUserDTO updatedUser)
        {
            var user = await _context.Users.FindAsync(userId)
                ?? throw new NotFoundException("No user found for this ID.");

            if (string.IsNullOrWhiteSpace(updatedUser.FirstName) &&
                string.IsNullOrWhiteSpace(updatedUser.LastName) &&
                string.IsNullOrWhiteSpace(updatedUser.Email) &&
                string.IsNullOrWhiteSpace(updatedUser.Gender))
            {
                throw new BadRequestException("At least one field must be provided to update.");
            }

            if (!string.IsNullOrWhiteSpace(updatedUser.Email))
            {
                var normalizedEmail = NormalizeEmail(updatedUser.Email);
                if (!string.Equals(normalizedEmail, user.Email, StringComparison.OrdinalIgnoreCase) &&
                    await CheckIfEmailExistsAsync(normalizedEmail))
                {
                    throw new ConflictException("Email already exists.");
                }
                user.Email = normalizedEmail;
            }

            if (!string.IsNullOrWhiteSpace(updatedUser.FirstName))
            {
                user.FirstName = updatedUser.FirstName.Trim();
            }

            if (!string.IsNullOrWhiteSpace(updatedUser.LastName))
            {
                user.LastName = updatedUser.LastName.Trim();
            }

            if (!string.IsNullOrWhiteSpace(updatedUser.Gender))
            {
                user.Gender = GenderConverter.GetUserGender(updatedUser.Gender);
            }

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteUser(int userId)
        {
            var user = await _context.Users.FindAsync(userId)
                ?? throw new NotFoundException("No user found for this ID.");

            var hasOrders = await _context.UserOrders.AnyAsync(o => o.UserId == userId);
            if (hasOrders)
            {
                throw new ConflictException("Cannot delete account with existing orders.");
            }

            _context.Users.Remove(user);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> ChangeUserPassword(int userId, ChangePasswordDTO password)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == userId)
                ?? throw new NotFoundException("User not found.");

            if (!VerifyPassword(password.OldPassword, user.Password))
            {
                throw new BadRequestException("Old password is not correct.");
            }

            if (VerifyPassword(password.NewPassword, user.Password))
            {
                throw new BadRequestException("Old and new password cannot be the same.");
            }

            user.Password = HashPassword(password.NewPassword);
            await _context.SaveChangesAsync();
            return true;
        }

        private string GenerateJwtToken(User user)
        {
            var jwtKey = _config["Jwt:Key"];
            if (string.IsNullOrWhiteSpace(jwtKey) || Encoding.UTF8.GetByteCount(jwtKey) < 32)
            {
                throw new InvalidOperationException("JWT signing key must be configured and at least 32 bytes long.");
            }

            var expiryMinutes = _config.GetValue<int>("Jwt:ExpiryMinutes", 120);
            var roleName = user.UserRole?.RoleName ?? "User";
            var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
            var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

            var userClaims = new List<Claim>
            {
                new("userid", user.UserId.ToString()),
                new("name", $"{user.FirstName} {user.LastName}"),
                new("email", user.Email),
                new(ClaimTypes.Role, roleName)
            };

            var tokenOptions = new JwtSecurityToken(
                issuer: _config["Jwt:Issuer"],
                audience: _config["Jwt:Audience"],
                claims: userClaims,
                expires: DateTime.UtcNow.AddMinutes(expiryMinutes),
                signingCredentials: credentials
            );

            return new JwtSecurityTokenHandler().WriteToken(tokenOptions);
        }

        private static string HashPassword(string password) => BCrypt.Net.BCrypt.HashPassword(password);

        private static bool VerifyPassword(string password, string hashedPassword) => BCrypt.Net.BCrypt.Verify(password, hashedPassword);
    }
}
