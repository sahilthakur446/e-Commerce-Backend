using AutoMapper;
using eCommerce.Data.Data;
using eCommerce.Data.DTOs;
using eCommerce.Data.Models;
using eCommerce.Data.Repository.Interface;
using eCommerce.Utilities.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace eCommerce.Data.Repository.Implementation
{
    public class UserProfileRepository : IUserProfileRepository
    {
        private readonly ApplicationDbContext _context;
        private readonly IMapper _mapper;

        public UserProfileRepository(ApplicationDbContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        public async Task<UserAddressDTO> GetUserAddress(int userId, int addressId, bool isAdmin = false)
        {
            var address = await _context.UserAddresses.AsNoTracking()
                .FirstOrDefaultAsync(a => a.UserAddressId == addressId)
                ?? throw new NotFoundException("No address found.");

            if (!isAdmin && address.UserId != userId)
            {
                throw new ForbiddenException("You do not have permission to access this address.");
            }

            return _mapper.Map<UserAddressDTO>(address);
        }

        public async Task<bool> SaveUserAddress(int userId, AddUserAddressDTO userAddress)
        {
            var newUserAddress = _mapper.Map<UserAddress>(userAddress);
            newUserAddress.UserId = userId;

            if (newUserAddress.IsDefault)
            {
                var existingDefaults = await _context.UserAddresses
                    .Where(a => a.IsDefault && a.UserId == userId)
                    .ToListAsync();
                foreach (var existing in existingDefaults)
                {
                    existing.IsDefault = false;
                }
            }

            await _context.UserAddresses.AddAsync(newUserAddress);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> UpdateUserAddress(int userId, int addressId, UpdateUserAddressDTO userAddress, bool isAdmin = false)
        {
            var address = await _context.UserAddresses.FindAsync(addressId)
                ?? throw new NotFoundException("No address found.");

            if (!isAdmin && address.UserId != userId)
            {
                throw new ForbiddenException("You do not have permission to modify this address.");
            }

            if (userAddress.IsDefault == true && !address.IsDefault)
            {
                var existingDefaults = await _context.UserAddresses
                    .Where(a => a.IsDefault && a.UserId == address.UserId && a.UserAddressId != addressId)
                    .ToListAsync();
                foreach (var existing in existingDefaults)
                {
                    existing.IsDefault = false;
                }
            }

            address.FullName = userAddress.FullName ?? address.FullName;
            address.MobileNumber = userAddress.MobileNumber ?? address.MobileNumber;
            address.HouseNumber = userAddress.HouseNumber ?? address.HouseNumber;
            address.Area = userAddress.Area ?? address.Area;
            address.Landmark = userAddress.Landmark ?? address.Landmark;
            address.City = userAddress.City ?? address.City;
            address.State = userAddress.State ?? address.State;
            address.Pincode = userAddress.Pincode ?? address.Pincode;
            address.IsDefault = userAddress.IsDefault ?? address.IsDefault;

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<UserAddressDTO> RetrieveDefaultUserAddress(int userId)
        {
            var userAddress = await _context.UserAddresses.AsNoTracking()
                .FirstOrDefaultAsync(u => u.UserId == userId && u.IsDefault)
                ?? throw new NotFoundException("No default address found.");

            return _mapper.Map<UserAddressDTO>(userAddress);
        }

        public async Task<List<UserAddressDTO>> GetUsersAllAddress(int userId)
        {
            var userAddresses = await _context.UserAddresses.AsNoTracking()
                .Where(u => u.UserId == userId)
                .OrderByDescending(u => u.IsDefault)
                .ThenBy(u => u.UserAddressId)
                .ToListAsync();

            return _mapper.Map<List<UserAddressDTO>>(userAddresses);
        }

        public async Task<bool> DeleteAddress(int userId, int addressId, bool isAdmin = false)
        {
            var userAddress = await _context.UserAddresses.FindAsync(addressId)
                ?? throw new NotFoundException("No address found for the specified ID.");

            if (!isAdmin && userAddress.UserId != userId)
            {
                throw new ForbiddenException("You do not have permission to delete this address.");
            }

            var usedInOrder = await _context.UserOrders.AnyAsync(o => o.UserAddressId == addressId);
            if (usedInOrder)
            {
                throw new ConflictException("Cannot delete an address that is used by an existing order.");
            }

            _context.UserAddresses.Remove(userAddress);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> SetDefaultAddress(int userId, int addressId, bool isAdmin = false)
        {
            var userAddress = await _context.UserAddresses.FindAsync(addressId)
                ?? throw new NotFoundException("No address found for the specified ID.");

            if (!isAdmin && userAddress.UserId != userId)
            {
                throw new ForbiddenException("You do not have permission to modify this address.");
            }

            var existingDefaults = await _context.UserAddresses
                .Where(a => a.UserId == userAddress.UserId && a.IsDefault && a.UserAddressId != addressId)
                .ToListAsync();

            foreach (var existing in existingDefaults)
            {
                existing.IsDefault = false;
            }

            userAddress.IsDefault = true;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<List<GetUserWishlistDTO>> GetUserAllWishlistProducts(int userId)
        {
            var wishlistItems = await _context.UserWishlists
                .AsNoTracking()
                .Where(w => w.UserId == userId)
                .Include(uw => uw.Product)
                    .ThenInclude(p => p.Brand)
                .OrderBy(uw => uw.UserWishlistId)
                .ToListAsync();

            return _mapper.Map<List<GetUserWishlistDTO>>(wishlistItems);
        }

        public async Task<bool> AddToWishlist(int userId, AddUserWishlistDTO wishlistedItem)
        {
            var productExists = await _context.Products.AnyAsync(p => p.ProductId == wishlistedItem.ProductId);
            if (!productExists)
            {
                throw new NotFoundException($"Product with ID {wishlistedItem.ProductId} not found.");
            }

            var alreadyExists = await _context.UserWishlists
                .AnyAsync(w => w.ProductId == wishlistedItem.ProductId && w.UserId == userId);
            if (alreadyExists)
            {
                throw new ConflictException("Product is already in the wishlist.");
            }

            var wishlistItem = new UserWishlist
            {
                UserId = userId,
                ProductId = wishlistedItem.ProductId
            };

            await _context.UserWishlists.AddAsync(wishlistItem);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteWishlistItem(int userId, int wishlistId, bool isAdmin = false)
        {
            var wishlistItem = await _context.UserWishlists
                .FirstOrDefaultAsync(w => w.UserWishlistId == wishlistId)
                ?? throw new NotFoundException("Wishlist item not found.");

            if (!isAdmin && wishlistItem.UserId != userId)
            {
                throw new ForbiddenException("You do not have permission to delete this wishlist item.");
            }

            _context.UserWishlists.Remove(wishlistItem);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
