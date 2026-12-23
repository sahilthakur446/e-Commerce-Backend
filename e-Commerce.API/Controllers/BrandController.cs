using eCommerce.Data.DTOs;
using eCommerce.Data.Repository.Interface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace e_Commerce.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class BrandController : ControllerBase
    {
        private readonly IBrandRepository _brandRepository;

        public BrandController(IBrandRepository brandRepository)
        {
            _brandRepository = brandRepository;
        }

        [HttpGet("GetBrand/{brandId:int}")]
        public async Task<IActionResult> GetBrand(int brandId)
        {
            var brand = await _brandRepository.GetBrandByIdAsync(brandId);
            return brand is not null ? Ok(brand) : NotFound(new { Message = "Brand not found." });
        }

        [HttpGet("GetBrandWithProducts/{brandId:int}")]
        public async Task<IActionResult> GetBrandWithProducts(int brandId)
        {
            var brand = await _brandRepository.GetBrandWithProductsAsync(brandId);
            return brand is not null ? Ok(brand) : NotFound(new { Message = "Brand not found." });
        }

        [HttpGet("GetBrandList")]
        public async Task<IActionResult> GetBrandList()
        {
            var brandList = await _brandRepository.GetBrandSummaryListAsync();
            return Ok(brandList);
        }

        [HttpGet("GetBrandsWithProductCounts")]
        public async Task<IActionResult> GetBrandsWithProductCounts()
        {
            var brandList = await _brandRepository.GetBrandsWithProductCountsAsync();
            return Ok(brandList);
        }

        [HttpGet("GetAllBrandsWithProducts")]
        public async Task<IActionResult> GetBrandDetailsList()
        {
            var brandList = await _brandRepository.GetAllBrandsWithProductsAsync();
            return Ok(brandList);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost("AddBrand")]
        public async Task<IActionResult> AddBrand([FromBody] CreateUpdateBrandDto brandDTO)
        {
            await _brandRepository.AddBrandAsync(brandDTO);
            return StatusCode(StatusCodes.Status201Created, new { Message = "Brand added successfully." });
        }

        [Authorize(Roles = "Admin")]
        [HttpPut("UpdateBrand/{brandId:int}")]
        public async Task<IActionResult> UpdateBrand(int brandId, [FromBody] CreateUpdateBrandDto brandDTO)
        {
            await _brandRepository.UpdateBrandAsync(brandId, brandDTO);
            return Ok(new { Message = "Brand updated successfully." });
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("DeleteBrand/{brandId:int}")]
        public async Task<IActionResult> DeleteBrand(int brandId)
        {
            await _brandRepository.DeleteBrandAsync(brandId);
            return Ok(new { Message = "Brand deleted successfully." });
        }
    }
}
