using eCommerce.Data.DTOs;

namespace eCommerce.Data.Repository.Interface
{
    public interface IUserOrderRepository
    {
        Task<List<OrderDetailsDTO>> GetUserOrderAsync(int userId);
        Task<List<AdminOrderDetailsDTO>> GetUserOrderListWithPaymentStatusAsync();
        Task<bool> ChangeOrderStatus(int orderId, string orderStatus);
        Task<OrderDetailsDTO> AddUserOrderAsync(int userId, AddUserOrderDTO userOrderDetails);
    }
}
