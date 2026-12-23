using eCommerce.Data.DTOs;
using eCommerce.Data.Repository.Interface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace e_Commerce.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CategoryController : ControllerBase
    {
        private readonly ICategoryRepository _categoryRepository;

        public CategoryController(ICategoryRepository categoryRepository)
        {
            _categoryRepository = categoryRepository;
        }

        [HttpGet("GetCategoryList")]
        public async Task<IActionResult> GetCategoryList()
        {
            var categoryList = await _categoryRepository.GetCategorySummaryListAsync();
            return Ok(categoryList);
        }

        [HttpGet("GetCategoriesWithProductCounts")]
        public async Task<IActionResult> GetCategoriesWithProductCounts()
        {
            var categoryList = await _categoryRepository.GetCategoriesWithProductCountsAsync();
            return Ok(categoryList);
        }

        [HttpGet("GetCategoryDetailsList")]
        public async Task<IActionResult> GetCategoryDetailsList()
        {
            var categoryList = await _categoryRepository.GetCategoryDetailsListAsync();
            return Ok(categoryList);
        }

        [HttpGet("GetCategoryProductList/{categoryId:int}")]
        public async Task<IActionResult> GetCategoryProductList(int categoryId)
        {
            var productList = await _categoryRepository.GetProductsForCategoryAsync(categoryId);
            return Ok(productList);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost("AddCategory")]
        public async Task<IActionResult> AddCategory([FromBody] AddCategoryDTO categoryDTO)
        {
            await _categoryRepository.CreateCategoryAsync(categoryDTO);
            return StatusCode(StatusCodes.Status201Created, new { Message = "Category added successfully." });
        }

        [Authorize(Roles = "Admin")]
        [HttpPut("UpdateCategory/{id:int}")]
        public async Task<IActionResult> UpdateCategory(int id, [FromBody] UpdateCategoryDTO categoryDTO)
        {
            await _categoryRepository.UpdateCategoryAsync(id, categoryDTO);
            return Ok(new { Message = "Category updated successfully." });
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("DeleteCategory/{categoryId:int}")]
        public async Task<IActionResult> DeleteCategory(int categoryId)
        {
            await _categoryRepository.DeleteCategoryAsync(categoryId);
            return Ok(new { Message = "Category deleted successfully." });
        }
    }
}
