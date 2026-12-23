using eCommerce.Data.DTOs;

namespace eCommerce.Data.Repository.Interface
{
    public interface IUserCartRepository
    {
        Task<List<GetUserCartDTO>> GetUserCartProducts(int userId);
        Task<decimal> GetUserCartTotalAsync(int userId);
        Task<bool> AddProductInCart(int userId, AddUserCartDTO cartItem);
        Task<bool> UpdateProductQuantityInCart(int userId, int userCartId, UpdateUserCartDTO updatedCart, bool isAdmin = false);
        Task<bool> RemoveProductFromCart(int userId, int userCartId, bool isAdmin = false);
        Task<bool> RemoveCart(int userId);
        Task<int> GetUserCartCount(int userId);
    }
}
