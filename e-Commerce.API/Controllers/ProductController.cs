using eCommerce.Data.DTOs;
using eCommerce.Data.Repository.Interface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace e_Commerce.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ProductController : ControllerBase
    {
        private readonly IProductRepository _productRepository;

        public ProductController(IProductRepository productRepository)
        {
            _productRepository = productRepository;
        }

        [HttpGet("GetProduct/{id:int}")]
        public async Task<IActionResult> GetProduct(int id)
        {
            var product = await _productRepository.GetProduct(id);
            return Ok(product);
        }

        [HttpGet("GetAllProducts")]
        public async Task<IActionResult> GetAllProducts()
        {
            var products = await _productRepository.GetAllProductsAsync();
            return Ok(products);
        }

        [HttpGet("GetProductsWithPagination")]
        public async Task<IActionResult> GetProductsWithPagination([FromQuery] int currentPage = 1, [FromQuery] int pageSize = 10)
        {
            var products = await _productRepository.GetAllProductsUsingPaginationAsync(currentPage, pageSize);
            return Ok(products);
        }

        [HttpGet("GetProductsAbovePrice/{minPrice:decimal}")]
        public async Task<IActionResult> GetProductsAbovePriceRange(decimal minPrice)
        {
            var products = await _productRepository.GetProductsAbovePriceAsync(minPrice);
            return Ok(products);
        }

        [HttpGet("GetProductsBelowPrice/{maxPrice:decimal}")]
        public async Task<IActionResult> GetProductsBelowPriceRange(decimal maxPrice)
        {
            var products = await _productRepository.GetProductsBelowPriceAsync(maxPrice);
            return Ok(products);
        }

        [HttpGet("GetProductsWithinPriceRange/{minPrice:decimal}/{maxPrice:decimal}")]
        public async Task<IActionResult> GetProductsWithinPriceRange(decimal minPrice, decimal maxPrice)
        {
            var products = await _productRepository.GetProductsWithinPriceRangeAsync(minPrice, maxPrice);
            return Ok(products);
        }

        [HttpGet("GetFilteredProducts")]
        public async Task<IActionResult> GetFilteredProducts(
            [FromQuery] decimal? minPrice,
            [FromQuery] decimal? maxPrice,
            [FromQuery] string? category,
            [FromQuery] int? categoryId,
            [FromQuery] int? brandId,
            [FromQuery] string? gender,
            [FromQuery] bool isNew = false)
        {
            var products = await _productRepository.GetProductsWithFiltersAsync(minPrice, maxPrice, category, categoryId, brandId, gender, isNew);
            return Ok(products);
        }

        [HttpGet("GetFilteredProductsWithPagination")]
        public async Task<IActionResult> GetFilteredProductsWithPagination(
            [FromQuery] int currentPage = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] decimal? minPrice = null,
            [FromQuery] decimal? maxPrice = null,
            [FromQuery] string? category = null,
            [FromQuery] int? categoryId = null,
            [FromQuery] int? brandId = null,
            [FromQuery] string? gender = null,
            [FromQuery] bool isNew = false)
        {
            var products = await _productRepository.GetProductsWithFiltersWithPaginationAsync(currentPage, pageSize, minPrice, maxPrice, category, categoryId, brandId, gender, isNew);
            return Ok(products);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost("AddProduct")]
        public async Task<IActionResult> AddProduct([FromForm] AddProductDTO product)
        {
            await _productRepository.AddProductAsync(product);
            return StatusCode(StatusCodes.Status201Created, new { Message = "Product added successfully." });
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("DeleteProduct/{id:int}")]
        public async Task<IActionResult> DeleteProduct(int id)
        {
            await _productRepository.DeleteProductAsync(id);
            return Ok(new { Message = "Product deleted successfully." });
        }

        [Authorize(Roles = "Admin")]
        [HttpPut("UpdateProduct/{id:int}")]
        public async Task<IActionResult> UpdateProduct(int id, [FromForm] UpdateProductDTO product)
        {
            await _productRepository.UpdateProductAsync(id, product);
            return Ok(new { Message = "Product updated successfully." });
        }
    }
}
