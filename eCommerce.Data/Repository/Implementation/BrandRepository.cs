using AutoMapper;
using eCommerce.Data.Data;
using eCommerce.Data.DTOs;
using eCommerce.Data.Models;
using eCommerce.Data.Repository.Interface;
using eCommerce.Utilities.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace eCommerce.Data.Repository.Implementation
{
    public class BrandRepository : IBrandRepository
    {
        private readonly ApplicationDbContext _dbContext;
        private readonly IMapper _mapper;

        public BrandRepository(ApplicationDbContext dbContext, IMapper mapper)
        {
            _dbContext = dbContext;
            _mapper = mapper;
        }

        public async Task<BrandDTO?> GetBrandByIdAsync(int brandId)
        {
            var brand = await _dbContext.Brands
                .AsNoTracking()
                .FirstOrDefaultAsync(b => b.BrandId == brandId);

            if (brand is null)
            {
                return null;
            }

            return new BrandDTO
            {
                BrandId = brand.BrandId,
                BrandName = brand.BrandName
            };
        }

        public async Task<BrandDTO?> GetBrandWithProductsAsync(int brandId)
        {
            var brand = await _dbContext.Brands
                .AsNoTracking()
                .Include(b => b.Products)
                    .ThenInclude(p => p.Category)
                .FirstOrDefaultAsync(b => b.BrandId == brandId);

            if (brand is null)
            {
                return null;
            }

            return new BrandDTO
            {
                BrandId = brand.BrandId,
                BrandName = brand.BrandName,
                ProductDTOs = _mapper.Map<List<ProductInfoDTO>>(brand.Products)
            };
        }

        public async Task<List<BrandWithProductCount>> GetBrandsWithProductCountsAsync()
        {
            return await _dbContext.Brands
                .AsNoTracking()
                .OrderBy(b => b.BrandName)
                .Select(b => new BrandWithProductCount
                {
                    BrandId = b.BrandId,
                    BrandName = b.BrandName,
                    ProductCount = b.Products.Count
                })
                .ToListAsync();
        }

        public async Task<List<BrandSummaryDTO>> GetBrandSummaryListAsync()
        {
            return await _dbContext.Brands
                .AsNoTracking()
                .OrderBy(b => b.BrandName)
                .Select(b => new BrandSummaryDTO
                {
                    BrandId = b.BrandId,
                    BrandName = b.BrandName
                })
                .ToListAsync();
        }

        public async Task<List<BrandDTO>> GetAllBrandsWithProductsAsync()
        {
            var brands = await _dbContext.Brands
                .AsNoTracking()
                .Include(b => b.Products)
                    .ThenInclude(p => p.Category)
                .OrderBy(b => b.BrandName)
                .ToListAsync();

            return brands.Select(brand => new BrandDTO
            {
                BrandId = brand.BrandId,
                BrandName = brand.BrandName,
                ProductDTOs = _mapper.Map<List<ProductInfoDTO>>(brand.Products)
            }).ToList();
        }

        public async Task<bool> AddBrandAsync(CreateUpdateBrandDto brandDTO)
        {
            var trimmedName = brandDTO.BrandName.Trim();
            if (string.IsNullOrWhiteSpace(trimmedName))
            {
                throw new BadRequestException("Brand name cannot be empty.");
            }

            var exists = await _dbContext.Brands.AnyAsync(b => b.BrandName.ToLower() == trimmedName.ToLower());
            if (exists)
            {
                throw new ConflictException($"Brand '{trimmedName}' already exists.");
            }

            var brand = new Brand { BrandName = trimmedName };
            await _dbContext.Brands.AddAsync(brand);
            await _dbContext.SaveChangesAsync();
            return true;
        }

        public async Task<bool> UpdateBrandAsync(int brandId, CreateUpdateBrandDto brandDTO)
        {
            var brand = await _dbContext.Brands.FindAsync(brandId)
                ?? throw new NotFoundException($"Brand with ID {brandId} not found.");

            var trimmedName = brandDTO.BrandName.Trim();
            if (string.IsNullOrWhiteSpace(trimmedName))
            {
                throw new BadRequestException("Brand name cannot be empty.");
            }

            var duplicate = await _dbContext.Brands
                .AnyAsync(b => b.BrandId != brandId && b.BrandName.ToLower() == trimmedName.ToLower());
            if (duplicate)
            {
                throw new ConflictException($"Brand '{trimmedName}' already exists.");
            }

            brand.BrandName = trimmedName;
            await _dbContext.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteBrandAsync(int brandId)
        {
            var brand = await _dbContext.Brands.FindAsync(brandId)
                ?? throw new NotFoundException($"Brand with ID {brandId} not found.");

            var hasProducts = await _dbContext.Products.AnyAsync(p => p.BrandId == brandId);
            if (hasProducts)
            {
                throw new ConflictException("Cannot delete brand while products belong to it.");
            }

            _dbContext.Brands.Remove(brand);
            await _dbContext.SaveChangesAsync();
            return true;
        }
    }
}
