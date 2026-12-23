using AutoMapper;
using eCommerce.Data.Data;
using eCommerce.Data.DTOs;
using eCommerce.Data.Models;
using eCommerce.Data.Repository.Interface;
using eCommerce.Utilities;
using eCommerce.Utilities.Exceptions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using static eCommerce.Utilities.GenderConverter;

namespace eCommerce.Data.Repository.Implementation
{
    public class ProductRepository : IProductRepository
    {
        private const long MaxImageBytes = 5 * 1024 * 1024; // 5 MB
        private const int MaxPageSize = 100;

        private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".png", ".webp"
        };

        private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            "image/jpeg", "image/png", "image/webp"
        };

        private readonly ApplicationDbContext _dbContext;
        private readonly IWebHostEnvironment _hostingEnvironment;
        private readonly IMapper _mapper;

        public ProductRepository(ApplicationDbContext dbContext, IWebHostEnvironment hostingEnvironment, IMapper mapper)
        {
            _dbContext = dbContext;
            _hostingEnvironment = hostingEnvironment;
            _mapper = mapper;
        }

        private static (int page, int size) ValidatePagination(int currentPage, int pageSize)
        {
            if (currentPage < 1)
            {
                throw new BadRequestException("currentPage must be at least 1.");
            }
            if (pageSize < 1 || pageSize > MaxPageSize)
            {
                throw new BadRequestException($"pageSize must be between 1 and {MaxPageSize}.");
            }
            return (currentPage, pageSize);
        }

        public async Task<List<ProductInfoDTO>> GetAllProductsAsync()
        {
            var products = await _dbContext.Products
                .AsNoTracking()
                .Include(p => p.Brand)
                .Include(p => p.Category)
                .OrderBy(p => p.ProductId)
                .ToListAsync();

            return _mapper.Map<List<ProductInfoDTO>>(products);
        }

        public async Task<ProductInfoDTOWithPagination> GetAllProductsUsingPaginationAsync(int currentPage, int pageSize)
        {
            var (page, size) = ValidatePagination(currentPage, pageSize);
            var query = _dbContext.Products.AsNoTracking();

            var totalCount = await query.CountAsync();
            var products = await query
                .Include(p => p.Brand)
                .Include(p => p.Category)
                .OrderBy(p => p.ProductId)
                .Skip((page - 1) * size)
                .Take(size)
                .ToListAsync();

            return new ProductInfoDTOWithPagination
            {
                ProductList = _mapper.Map<List<ProductInfoDTO>>(products),
                TotalCount = totalCount,
                TotalPages = totalCount == 0 ? 0 : (int)Math.Ceiling((double)totalCount / size)
            };
        }

        public async Task<ProductInfoDTO> GetProduct(int id)
        {
            var product = await _dbContext.Products
                .AsNoTracking()
                .Include(p => p.Brand)
                .Include(p => p.Category)
                .FirstOrDefaultAsync(p => p.ProductId == id)
                ?? throw new NotFoundException($"Product with ID {id} not found.");

            return _mapper.Map<ProductInfoDTO>(product);
        }

        public async Task<List<ProductInfoDTO>> GetProductsAbovePriceAsync(decimal minPrice)
        {
            var products = await _dbContext.Products
                .AsNoTracking()
                .Include(p => p.Brand)
                .Include(p => p.Category)
                .Where(p => p.Price >= minPrice)
                .OrderBy(p => p.Price)
                .ThenBy(p => p.ProductId)
                .ToListAsync();

            return _mapper.Map<List<ProductInfoDTO>>(products);
        }

        public async Task<List<ProductInfoDTO>> GetProductsBelowPriceAsync(decimal maxPrice)
        {
            var products = await _dbContext.Products
                .AsNoTracking()
                .Include(p => p.Brand)
                .Include(p => p.Category)
                .Where(p => p.Price <= maxPrice)
                .OrderBy(p => p.Price)
                .ThenBy(p => p.ProductId)
                .ToListAsync();

            return _mapper.Map<List<ProductInfoDTO>>(products);
        }

        public async Task<List<ProductInfoDTO>> GetProductsWithinPriceRangeAsync(decimal minPrice, decimal maxPrice)
        {
            if (minPrice > maxPrice)
            {
                throw new BadRequestException("minPrice cannot be greater than maxPrice.");
            }

            var products = await _dbContext.Products
                .AsNoTracking()
                .Include(p => p.Brand)
                .Include(p => p.Category)
                .Where(p => p.Price >= minPrice && p.Price <= maxPrice)
                .OrderBy(p => p.Price)
                .ThenBy(p => p.ProductId)
                .ToListAsync();

            return _mapper.Map<List<ProductInfoDTO>>(products);
        }

        private IQueryable<Product> BuildFilteredQuery(decimal? minPrice, decimal? maxPrice, string? category, int? categoryId, int? brandId, string? gender, bool isNew)
        {
            if (minPrice.HasValue && maxPrice.HasValue && minPrice.Value > maxPrice.Value)
            {
                throw new BadRequestException("minPrice cannot be greater than maxPrice.");
            }

            var query = _dbContext.Products.AsNoTracking().AsQueryable();

            if (minPrice.HasValue)
            {
                query = query.Where(p => p.Price >= minPrice.Value);
            }

            if (maxPrice.HasValue)
            {
                query = query.Where(p => p.Price <= maxPrice.Value);
            }

            if (categoryId.HasValue)
            {
                query = query.Where(p => p.CategoryId == categoryId.Value);
            }

            if (brandId.HasValue)
            {
                query = query.Where(p => p.BrandId == brandId.Value);
            }

            if (!string.IsNullOrWhiteSpace(gender))
            {
                var targetGender = GenderConverter.GetTargetGender(gender);
                query = query.Where(p => p.TargetGender == targetGender);
            }

            if (!string.IsNullOrWhiteSpace(category))
            {
                var normalizedCategory = category.Trim().ToLower();
                query = query.Where(p => p.Category.CategoryName.ToLower() == normalizedCategory);
            }

            query = isNew
                ? query.OrderByDescending(p => p.DateAdded).ThenBy(p => p.ProductId)
                : query.OrderBy(p => p.ProductId);

            return query;
        }

        public async Task<List<ProductInfoDTO>> GetProductsWithFiltersAsync(decimal? minPrice, decimal? maxPrice, string? category, int? categoryId, int? brandId, string? gender, bool isNew)
        {
            var productList = await BuildFilteredQuery(minPrice, maxPrice, category, categoryId, brandId, gender, isNew)
                .Include(p => p.Brand)
                .Include(p => p.Category)
                .ToListAsync();

            return _mapper.Map<List<ProductInfoDTO>>(productList);
        }

        public async Task<ProductInfoDTOWithPagination> GetProductsWithFiltersWithPaginationAsync(int currentPage, int pageSize, decimal? minPrice, decimal? maxPrice, string? category, int? categoryId, int? brandId, string? gender, bool isNew)
        {
            var (page, size) = ValidatePagination(currentPage, pageSize);
            var query = BuildFilteredQuery(minPrice, maxPrice, category, categoryId, brandId, gender, isNew);

            var totalCount = await query.CountAsync();
            var productList = await query
                .Include(p => p.Brand)
                .Include(p => p.Category)
                .Skip((page - 1) * size)
                .Take(size)
                .ToListAsync();

            return new ProductInfoDTOWithPagination
            {
                ProductList = _mapper.Map<List<ProductInfoDTO>>(productList),
                TotalCount = totalCount,
                TotalPages = totalCount == 0 ? 0 : (int)Math.Ceiling((double)totalCount / size)
            };
        }

        private string GetImagesRootPath()
        {
            var webRoot = string.IsNullOrWhiteSpace(_hostingEnvironment.WebRootPath)
                ? Path.Combine(_hostingEnvironment.ContentRootPath, "wwwroot")
                : _hostingEnvironment.WebRootPath;

            return Path.GetFullPath(Path.Combine(webRoot, "images"));
        }

        private static string SanitizeFolderName(string name)
        {
            var sanitized = new string(name.Trim().ToLowerInvariant()
                .Where(c => char.IsLetterOrDigit(c) || c == '-' || c == '_')
                .ToArray());

            return string.IsNullOrWhiteSpace(sanitized) ? "general" : sanitized;
        }

        private async Task<string> SaveImageAsync(int categoryId, IFormFile imageFile)
        {
            if (imageFile.Length == 0)
            {
                throw new BadRequestException("Image file cannot be empty.");
            }

            if (imageFile.Length > MaxImageBytes)
            {
                throw new BadRequestException("Image file size cannot exceed 5 MB.");
            }

            var extension = Path.GetExtension(imageFile.FileName);
            if (string.IsNullOrWhiteSpace(extension) || !AllowedExtensions.Contains(extension))
            {
                throw new BadRequestException("Only .jpg, .jpeg, .png, and .webp image files are allowed.");
            }

            if (!string.IsNullOrWhiteSpace(imageFile.ContentType) && !AllowedContentTypes.Contains(imageFile.ContentType))
            {
                throw new BadRequestException("Invalid image content type.");
            }

            var category = await _dbContext.Categories.AsNoTracking().FirstOrDefaultAsync(c => c.CategoryId == categoryId)
                ?? throw new NotFoundException($"Category with ID {categoryId} not found.");

            var imagesRoot = GetImagesRootPath();
            var safeFolder = SanitizeFolderName(category.CategoryName);
            var targetFolder = Path.GetFullPath(Path.Combine(imagesRoot, safeFolder));

            if (!targetFolder.StartsWith(imagesRoot + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            {
                throw new BadRequestException("Invalid image folder path.");
            }

            Directory.CreateDirectory(targetFolder);

            var uniqueFileName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
            var fullImagePath = Path.Combine(targetFolder, uniqueFileName);

            await using (var fileStream = new FileStream(fullImagePath, FileMode.CreateNew))
            {
                await imageFile.CopyToAsync(fileStream);
            }

            return Path.Combine("images", safeFolder, uniqueFileName).Replace('\\', '/');
        }

        private void DeleteImage(string? imagePath)
        {
            if (string.IsNullOrWhiteSpace(imagePath))
            {
                return;
            }

            var imagesRoot = GetImagesRootPath();
            var webRoot = Directory.GetParent(imagesRoot)?.FullName ?? imagesRoot;
            var normalizedRelative = imagePath.Replace('/', Path.DirectorySeparatorChar).TrimStart(Path.DirectorySeparatorChar);
            var fullPath = Path.GetFullPath(Path.Combine(webRoot, normalizedRelative));

            if (!fullPath.StartsWith(imagesRoot + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            {
                return;
            }

            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }
        }

        public async Task<bool> AddProductAsync(AddProductDTO productDto)
        {
            if (productDto.Image is null)
            {
                throw new BadRequestException("Please provide a product image.");
            }

            var brandExists = await _dbContext.Brands.AnyAsync(b => b.BrandId == productDto.BrandId);
            if (!brandExists)
            {
                throw new NotFoundException($"Brand with ID {productDto.BrandId} not found.");
            }

            var categoryExists = await _dbContext.Categories.AnyAsync(c => c.CategoryId == productDto.CategoryId);
            if (!categoryExists)
            {
                throw new NotFoundException($"Category with ID {productDto.CategoryId} not found.");
            }

            var savedImagePath = await SaveImageAsync(productDto.CategoryId, productDto.Image);
            try
            {
                var product = _mapper.Map<Product>(productDto);
                product.ProductName = productDto.ProductName.Trim();
                product.ProductDescription = productDto.ProductDescription.Trim();
                product.ImagePath = savedImagePath;
                product.DateAdded = DateTime.UtcNow;

                await _dbContext.Products.AddAsync(product);
                await _dbContext.SaveChangesAsync();
                return true;
            }
            catch
            {
                DeleteImage(savedImagePath);
                throw;
            }
        }

        public async Task<bool> UpdateProductAsync(int id, UpdateProductDTO productDTO)
        {
            var product = await _dbContext.Products.FindAsync(id)
                ?? throw new NotFoundException($"Product with ID {id} not found.");

            var targetCategoryId = productDTO.CategoryId ?? product.CategoryId;
            if (productDTO.CategoryId.HasValue && productDTO.CategoryId.Value != product.CategoryId)
            {
                var categoryExists = await _dbContext.Categories.AnyAsync(c => c.CategoryId == targetCategoryId);
                if (!categoryExists)
                {
                    throw new NotFoundException($"Category with ID {targetCategoryId} not found.");
                }
            }

            if (productDTO.BrandId.HasValue && productDTO.BrandId.Value != product.BrandId)
            {
                var brandExists = await _dbContext.Brands.AnyAsync(b => b.BrandId == productDTO.BrandId.Value);
                if (!brandExists)
                {
                    throw new NotFoundException($"Brand with ID {productDTO.BrandId.Value} not found.");
                }
            }

            string? newImagePath = null;
            string? oldImagePath = null;
            if (productDTO.Image is not null)
            {
                oldImagePath = product.ImagePath;
                newImagePath = await SaveImageAsync(targetCategoryId, productDTO.Image);
            }

            try
            {
                product.ProductName = string.IsNullOrWhiteSpace(productDTO.ProductName)
                    ? product.ProductName
                    : productDTO.ProductName.Trim();
                product.ProductDescription = productDTO.ProductDescription ?? product.ProductDescription;
                if (!string.IsNullOrWhiteSpace(productDTO.TargetGender))
                {
                    product.TargetGender = GetTargetGender(productDTO.TargetGender);
                }
                product.Price = productDTO.Price ?? product.Price;
                product.StockQuantity = productDTO.StockQuantity ?? product.StockQuantity;
                product.CategoryId = targetCategoryId;
                product.BrandId = productDTO.BrandId ?? product.BrandId;
                if (newImagePath is not null)
                {
                    product.ImagePath = newImagePath;
                }

                await _dbContext.SaveChangesAsync();
            }
            catch
            {
                if (newImagePath is not null)
                {
                    DeleteImage(newImagePath);
                }
                throw;
            }

            if (oldImagePath is not null)
            {
                DeleteImage(oldImagePath);
            }

            return true;
        }

        public async Task<bool> DeleteProductAsync(int id)
        {
            var product = await _dbContext.Products.FindAsync(id)
                ?? throw new NotFoundException($"Product with ID {id} not found.");

            var inOrders = await _dbContext.UserOrderItems.AnyAsync(oi => oi.ProductId == id);
            if (inOrders)
            {
                throw new ConflictException("Cannot delete product that appears in existing orders.");
            }

            var imagePath = product.ImagePath;
            _dbContext.Products.Remove(product);
            await _dbContext.SaveChangesAsync();
            DeleteImage(imagePath);
            return true;
        }
    }
}
