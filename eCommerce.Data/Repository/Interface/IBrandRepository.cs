using eCommerce.Data.DTOs;

namespace eCommerce.Data.Repository.Interface
{
    public interface IBrandRepository
    {
        Task<BrandDTO?> GetBrandByIdAsync(int brandId);
        Task<BrandDTO?> GetBrandWithProductsAsync(int brandId);
        Task<List<BrandWithProductCount>> GetBrandsWithProductCountsAsync();
        Task<List<BrandSummaryDTO>> GetBrandSummaryListAsync();
        Task<List<BrandDTO>> GetAllBrandsWithProductsAsync();
        Task<bool> AddBrandAsync(CreateUpdateBrandDto brandDTO);
        Task<bool> UpdateBrandAsync(int id, CreateUpdateBrandDto brandDTO);
        Task<bool> DeleteBrandAsync(int brandId);
    }
}
