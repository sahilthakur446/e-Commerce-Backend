using AutoMapper;
using eCommerce.Data.Data;
using eCommerce.Data.DTOs;
using eCommerce.Data.Models;
using eCommerce.Data.Repository.Interface;
using eCommerce.Utilities.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace eCommerce.Data.Repository.Implementation
{
    public class UserCartRepository : IUserCartRepository
    {
        private const int MaxCartQuantityPerProduct = 5;

        private readonly IMapper _mapper;
        private readonly ApplicationDbContext _context;

        public UserCartRepository(IMapper mapper, ApplicationDbContext context)
        {
            _mapper = mapper;
            _context = context;
        }

        public async Task<bool> AddProductInCart(int userId, AddUserCartDTO product)
        {
            var dbProduct = await _context.Products.AsNoTracking()
                .FirstOrDefaultAsync(p => p.ProductId == product.ProductId)
                ?? throw new NotFoundException($"Product with ID {product.ProductId} not found.");

            if (dbProduct.StockQuantity <= 0)
            {
                throw new BadRequestException("This product is currently out of stock.");
            }

            var existingItem = await _context.UserCarts
                .FirstOrDefaultAsync(u => u.ProductId == product.ProductId && u.UserId == userId);

            if (existingItem is not null)
            {
                if (existingItem.Quantity >= MaxCartQuantityPerProduct)
                {
                    throw new BadRequestException($"Cannot add more than {MaxCartQuantityPerProduct} units of a product.");
                }
                if (existingItem.Quantity + 1 > dbProduct.StockQuantity)
                {
                    throw new BadRequestException($"Only {dbProduct.StockQuantity} unit(s) available in stock.");
                }

                existingItem.Quantity += 1;
                await _context.SaveChangesAsync();
                return true;
            }

            var cartProduct = new UserCart
            {
                UserId = userId,
                ProductId = product.ProductId,
                Quantity = 1
            };

            await _context.UserCarts.AddAsync(cartProduct);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<int> GetUserCartCount(int userId)
        {
            return await _context.UserCarts
                .AsNoTracking()
                .Where(u => u.UserId == userId)
                .SumAsync(u => u.Quantity);
        }

        public async Task<decimal> GetUserCartTotalAsync(int userId)
        {
            var items = await _context.UserCarts
                .AsNoTracking()
                .Include(u => u.Product)
                .Where(u => u.UserId == userId)
                .ToListAsync();

            return items.Sum(i => i.Product.Price * i.Quantity);
        }

        public async Task<List<GetUserCartDTO>> GetUserCartProducts(int userId)
        {
            var cartList = await _context.UserCarts
                .AsNoTracking()
                .Where(u => u.UserId == userId)
                .Include(uc => uc.Product)
                    .ThenInclude(p => p.Brand)
                .OrderBy(uc => uc.UserCartId)
                .ToListAsync();

            return _mapper.Map<List<GetUserCartDTO>>(cartList);
        }

        public async Task<bool> RemoveProductFromCart(int userId, int userCartId, bool isAdmin = false)
        {
            var cartItem = await _context.UserCarts.FindAsync(userCartId)
                ?? throw new NotFoundException($"Cart item with ID {userCartId} not found.");

            if (!isAdmin && cartItem.UserId != userId)
            {
                throw new ForbiddenException("You do not have permission to modify this cart item.");
            }

            _context.UserCarts.Remove(cartItem);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> RemoveCart(int userId)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var userCart = await _context.UserCarts
                    .Where(c => c.UserId == userId)
                    .ToListAsync();

                if (userCart.Count > 0)
                {
                    _context.UserCarts.RemoveRange(userCart);
                    await _context.SaveChangesAsync();
                }

                await transaction.CommitAsync();
                return true;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<bool> UpdateProductQuantityInCart(int userId, int userCartId, UpdateUserCartDTO updatedCart, bool isAdmin = false)
        {
            var cartItem = await _context.UserCarts
                .Include(c => c.Product)
                .FirstOrDefaultAsync(c => c.UserCartId == userCartId)
                ?? throw new NotFoundException($"Cart item with ID {userCartId} not found.");

            if (!isAdmin && cartItem.UserId != userId)
            {
                throw new ForbiddenException("You do not have permission to modify this cart item.");
            }

            if (updatedCart.Quantity < 0)
            {
                throw new BadRequestException("Quantity cannot be negative.");
            }

            if (updatedCart.Quantity == 0)
            {
                _context.UserCarts.Remove(cartItem);
                await _context.SaveChangesAsync();
                return true;
            }

            if (updatedCart.Quantity > MaxCartQuantityPerProduct)
            {
                throw new BadRequestException($"Cannot add more than {MaxCartQuantityPerProduct} units of a product.");
            }

            if (updatedCart.Quantity > cartItem.Product.StockQuantity)
            {
                throw new BadRequestException($"Only {cartItem.Product.StockQuantity} unit(s) available in stock.");
            }

            cartItem.Quantity = updatedCart.Quantity;
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
