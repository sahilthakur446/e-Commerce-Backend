using eCommerce.Data.DTOs;

namespace eCommerce.Data.Repository.Interface
{
    public interface IUserProfileRepository
    {
        Task<UserAddressDTO> GetUserAddress(int userId, int addressId, bool isAdmin = false);
        Task<List<UserAddressDTO>> GetUsersAllAddress(int userId);
        Task<UserAddressDTO> RetrieveDefaultUserAddress(int userId);
        Task<bool> SaveUserAddress(int userId, AddUserAddressDTO userAddress);
        Task<bool> UpdateUserAddress(int userId, int addressId, UpdateUserAddressDTO userAddress, bool isAdmin = false);
        Task<bool> SetDefaultAddress(int userId, int addressId, bool isAdmin = false);
        Task<bool> DeleteAddress(int userId, int addressId, bool isAdmin = false);
        Task<List<GetUserWishlistDTO>> GetUserAllWishlistProducts(int userId);
        Task<bool> AddToWishlist(int userId, AddUserWishlistDTO wishlistedItem);
        Task<bool> DeleteWishlistItem(int userId, int wishlistId, bool isAdmin = false);
    }
}
