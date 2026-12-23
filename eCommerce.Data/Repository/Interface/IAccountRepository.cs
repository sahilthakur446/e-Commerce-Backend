using eCommerce.Data.DTOs;

namespace eCommerce.Data.Repository.Interface
{
    public interface IAccountRepository
    {
        Task<bool> Register(RegisterDTO user);
        Task<string?> Login(LoginDTO user);
        Task<bool> CheckIfEmailExistsAsync(string email);
        Task<UpdateUserDTO> GetUserInfo(int userId);
        Task<bool> EditUserInformation(int userId, UpdateUserDTO updatedUser);
        Task<bool> DeleteUser(int userId);
        Task<bool> ChangeUserPassword(int userId, ChangePasswordDTO password);
    }
}
