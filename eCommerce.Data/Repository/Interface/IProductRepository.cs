using eCommerce.Data.DTOs;

namespace eCommerce.Data.Repository.Interface
{
    public interface IProductRepository
    {
        Task<List<ProductInfoDTO>> GetAllProductsAsync();
        Task<ProductInfoDTOWithPagination> GetAllProductsUsingPaginationAsync(int currentPage, int pageSize);
        Task<ProductInfoDTO> GetProduct(int id);
        Task<List<ProductInfoDTO>> GetProductsAbovePriceAsync(decimal minPrice);
        Task<List<ProductInfoDTO>> GetProductsBelowPriceAsync(decimal maxPrice);
        Task<List<ProductInfoDTO>> GetProductsWithinPriceRangeAsync(decimal minPrice, decimal maxPrice);
        Task<List<ProductInfoDTO>> GetProductsWithFiltersAsync(decimal? minPrice, decimal? maxPrice, string? category, int? categoryId, int? brandId, string? gender, bool isNew);
        Task<ProductInfoDTOWithPagination> GetProductsWithFiltersWithPaginationAsync(int currentPage, int pageSize, decimal? minPrice, decimal? maxPrice, string? category, int? categoryId, int? brandId, string? gender, bool isNew);
        Task<bool> AddProductAsync(AddProductDTO product);
        Task<bool> DeleteProductAsync(int id);
        Task<bool> UpdateProductAsync(int id, UpdateProductDTO productDTO);
    }
}
