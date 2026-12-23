using AutoMapper;
using eCommerce.Data.Data;
using eCommerce.Data.DTOs;
using eCommerce.Data.Models;
using eCommerce.Data.Repository.Interface;
using eCommerce.Data.Services;
using eCommerce.Utilities.Enums;
using eCommerce.Utilities.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace eCommerce.Data.Repository.Implementation
{
    public class UserOrderRepository : IUserOrderRepository
    {
        private readonly ApplicationDbContext _context;
        private readonly IMapper _mapper;
        private readonly IPaymentService _paymentService;
        private readonly ILogger<UserOrderRepository> _logger;

        public UserOrderRepository(
            ApplicationDbContext context,
            IMapper mapper,
            IPaymentService paymentService,
            ILogger<UserOrderRepository> logger)
        {
            _context = context;
            _mapper = mapper;
            _paymentService = paymentService;
            _logger = logger;
        }

        public async Task<List<OrderDetailsDTO>> GetUserOrderAsync(int userId)
        {
            var userOrders = await _context.UserOrders
                .AsNoTracking()
                .Include(o => o.UserOrderItems)
                    .ThenInclude(i => i.Product)
                        .ThenInclude(p => p.Brand)
                .Where(o => o.UserId == userId)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            return _mapper.Map<List<OrderDetailsDTO>>(userOrders);
        }

        public async Task<List<AdminOrderDetailsDTO>> GetUserOrderListWithPaymentStatusAsync()
        {
            var userOrders = await _context.UserOrders
                .AsNoTracking()
                .Include(o => o.UserOrderItems)
                    .ThenInclude(i => i.Product)
                        .ThenInclude(p => p.Brand)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            var orderDtos = _mapper.Map<List<AdminOrderDetailsDTO>>(userOrders);

            foreach (var dto in orderDtos)
            {
                dto.PaymentStatus = await SafeGetPaymentStatusAsync(dto.PaymentId);
            }

            return orderDtos;
        }

        private async Task<string> SafeGetPaymentStatusAsync(string paymentId)
        {
            if (string.IsNullOrWhiteSpace(paymentId))
            {
                return "missing";
            }

            try
            {
                return await _paymentService.GetPaymentStatusAsync(paymentId);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not fetch payment status for PaymentId {PaymentId}", paymentId);
                return "unavailable";
            }
        }

        public async Task<bool> ChangeOrderStatus(int orderId, string orderStatus)
        {
            var order = await _context.UserOrders.FindAsync(orderId)
                ?? throw new NotFoundException($"Order with ID {orderId} not found.");

            var nextStatus = OrderStatusHelper.Parse(orderStatus);
            if (!OrderStatusHelper.CanTransition(order.Status, nextStatus))
            {
                throw new BadRequestException($"Cannot transition order from '{order.Status}' to '{nextStatus}'.");
            }

            order.Status = nextStatus;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<OrderDetailsDTO> AddUserOrderAsync(int userId, AddUserOrderDTO userOrderDetails)
        {
            if (string.IsNullOrWhiteSpace(userOrderDetails.PaymentId))
            {
                throw new BadRequestException("Payment ID is required.");
            }

            var paymentId = userOrderDetails.PaymentId.Trim();

            var duplicatePayment = await _context.UserOrders.AnyAsync(o => o.PaymentId == paymentId);
            if (duplicatePayment)
            {
                throw new ConflictException("An order with this payment ID already exists.");
            }

            var addressExists = await _context.UserAddresses
                .AnyAsync(a => a.UserAddressId == userOrderDetails.UserAddressId && a.UserId == userId);
            if (!addressExists)
            {
                throw new NotFoundException("Shipping address not found for this user.");
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var cartItems = await _context.UserCarts
                    .Include(c => c.Product)
                        .ThenInclude(p => p.Brand)
                    .Where(c => c.UserId == userId)
                    .ToListAsync();

                if (cartItems.Count == 0)
                {
                    throw new BadRequestException("Your cart is empty.");
                }

                decimal totalAmount = 0m;
                foreach (var item in cartItems)
                {
                    if (item.Quantity <= 0)
                    {
                        throw new BadRequestException($"Invalid quantity for product '{item.Product.ProductName}'.");
                    }
                    if (item.Product.StockQuantity < item.Quantity)
                    {
                        throw new BadRequestException(
                            $"Insufficient stock for '{item.Product.ProductName}'. Available: {item.Product.StockQuantity}.");
                    }
                    totalAmount += item.Product.Price * item.Quantity;
                }

                var paymentVerification = await _paymentService.VerifyCapturedPaymentAsync(paymentId, totalAmount);
                if (!paymentVerification.IsCaptured)
                {
                    throw new BadRequestException(
                        $"Payment verification failed (status: '{paymentVerification.Status}', paid: {paymentVerification.AmountPaid}, expected: {totalAmount}).");
                }

                var newOrder = new UserOrder
                {
                    UserId = userId,
                    PaymentId = paymentId,
                    TotalAmount = totalAmount,
                    UserAddressId = userOrderDetails.UserAddressId,
                    OrderDate = DateTime.UtcNow,
                    Status = OrderStatus.Pending,
                    UserOrderItems = cartItems.Select(item => new UserOrderItem
                    {
                        ProductId = item.ProductId,
                        Quantity = item.Quantity,
                        Price = item.Product.Price
                    }).ToList()
                };

                foreach (var item in cartItems)
                {
                    item.Product.StockQuantity -= item.Quantity;
                    item.Product.TimesBought += item.Quantity;
                }

                await _context.UserOrders.AddAsync(newOrder);
                _context.UserCarts.RemoveRange(cartItems);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                var createdOrder = await _context.UserOrders
                    .AsNoTracking()
                    .Include(o => o.UserOrderItems)
                        .ThenInclude(i => i.Product)
                            .ThenInclude(p => p.Brand)
                    .FirstAsync(o => o.UserOrderId == newOrder.UserOrderId);

                return _mapper.Map<OrderDetailsDTO>(createdOrder);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
    }
}
