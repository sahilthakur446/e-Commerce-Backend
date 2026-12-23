using AutoMapper;
using eCommerce.Data.Data;
using eCommerce.Data.DTOs;
using eCommerce.Data.Models;
using eCommerce.Data.Repository.Interface;
using eCommerce.Utilities.Exceptions;
using Microsoft.EntityFrameworkCore;
using static eCommerce.Utilities.GenderConverter;

namespace eCommerce.Data.Repository.Implementation
{
    public class CategoryRepository : ICategoryRepository
    {
        private readonly ApplicationDbContext _dbContext;
        private readonly IMapper _mapper;

        public CategoryRepository(ApplicationDbContext dbContext, IMapper mapper)
        {
            _dbContext = dbContext;
            _mapper = mapper;
        }

        public async Task<List<CategorySummaryDTO>> GetCategorySummaryListAsync()
        {
            return await _dbContext.Categories
                .AsNoTracking()
                .OrderBy(c => c.CategoryName)
                .Select(c => new CategorySummaryDTO
                {
                    CategoryId = c.CategoryId,
                    CategoryName = c.CategoryName
                })
                .ToListAsync();
        }

        public async Task<List<CategoryWithProductCount>> GetCategoriesWithProductCountsAsync()
        {
            var categories = await _dbContext.Categories
                .AsNoTracking()
                .OrderBy(c => c.CategoryName)
                .Select(c => new
                {
                    c.CategoryId,
                    c.CategoryName,
                    c.CategoryTargetGender,
                    ProductCount = c.products.Count
                })
                .ToListAsync();

            return categories.Select(c => new CategoryWithProductCount
            {
                CategoryId = c.CategoryId,
                CategoryName = c.CategoryName,
                TargetGender = GetTargetGenderString(c.CategoryTargetGender),
                ProductCount = c.ProductCount
            }).ToList();
        }

        public async Task<List<CategoryDTO>> GetCategoryDetailsListAsync()
        {
            var categories = await _dbContext.Categories
                .AsNoTracking()
                .Include(c => c.products)
                    .ThenInclude(p => p.Brand)
                .OrderBy(c => c.CategoryName)
                .ToListAsync();

            return categories.Select(category => new CategoryDTO
            {
                CategoryId = category.CategoryId,
                CategoryName = category.CategoryName,
                TargetGender = GetTargetGenderString(category.CategoryTargetGender),
                ProductDTOs = _mapper.Map<List<ProductInfoDTO>>(category.products)
            }).ToList();
        }

        public async Task<List<ProductInfoDTO>> GetProductsForCategoryAsync(int categoryId)
        {
            var category = await _dbContext.Categories
                .AsNoTracking()
                .Include(c => c.products)
                    .ThenInclude(p => p.Brand)
                .FirstOrDefaultAsync(c => c.CategoryId == categoryId)
                ?? throw new NotFoundException($"Category with ID {categoryId} not found.");

            return _mapper.Map<List<ProductInfoDTO>>(category.products);
        }

        public async Task<bool> CreateCategoryAsync(AddCategoryDTO categoryDTO)
        {
            var trimmedName = categoryDTO.CategoryName.Trim();
            if (string.IsNullOrWhiteSpace(trimmedName))
            {
                throw new BadRequestException("Category name cannot be empty.");
            }

            var targetGender = GetTargetGender(categoryDTO.TargetGender);
            var exists = await _dbContext.Categories.AnyAsync(c =>
                c.CategoryName.ToLower() == trimmedName.ToLower() && c.CategoryTargetGender == targetGender);
            if (exists)
            {
                throw new ConflictException($"Category '{trimmedName}' for '{targetGender}' already exists.");
            }

            var category = new Category
            {
                CategoryName = trimmedName,
                CategoryTargetGender = targetGender
            };

            await _dbContext.Categories.AddAsync(category);
            await _dbContext.SaveChangesAsync();
            return true;
        }

        public async Task<bool> UpdateCategoryAsync(int id, UpdateCategoryDTO categoryDTO)
        {
            var category = await _dbContext.Categories.FindAsync(id)
                ?? throw new NotFoundException($"Category with ID {id} not found.");

            var newName = string.IsNullOrWhiteSpace(categoryDTO.CategoryName)
                ? category.CategoryName
                : categoryDTO.CategoryName.Trim();
            var newGender = !string.IsNullOrWhiteSpace(categoryDTO.TargetGender)
                ? GetTargetGender(categoryDTO.TargetGender)
                : category.CategoryTargetGender;

            var duplicate = await _dbContext.Categories.AnyAsync(c =>
                c.CategoryId != id &&
                c.CategoryName.ToLower() == newName.ToLower() &&
                c.CategoryTargetGender == newGender);
            if (duplicate)
            {
                throw new ConflictException($"Category '{newName}' for '{newGender}' already exists.");
            }

            category.CategoryName = newName;
            category.CategoryTargetGender = newGender;
            await _dbContext.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteCategoryAsync(int categoryId)
        {
            var category = await _dbContext.Categories.FindAsync(categoryId)
                ?? throw new NotFoundException($"Category with ID {categoryId} not found.");

            var hasProducts = await _dbContext.Products.AnyAsync(p => p.CategoryId == categoryId);
            if (hasProducts)
            {
                throw new ConflictException("Cannot delete category while products belong to it.");
            }

            _dbContext.Categories.Remove(category);
            await _dbContext.SaveChangesAsync();
            return true;
        }
    }
}
