using abibas_back.DTOs;
using abibas_back.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace abibas_back.Controllers
{
    /// <summary>
    /// Контроллер продуктов
    /// </summary>
    [ApiController]
    [Route("product")]
    public class ProductController : ControllerBase
    {
        private readonly AppDbContext _context;
        public ProductController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        [Route("{id}")]
        public async Task<ActionResult<ProductDetailDTO>> GetProductById(long productId)
        {
            var prod = await _context.ProductItems.FirstOrDefaultAsync(i => i.Id == productId);

            if (prod == null) 
                return NotFound("Продукт не найден");

            var res = new ProductDetailDTO
            {
                Title = prod.Title,
                Description = prod.Description,
                ShortDescription = prod.ShortDescription,
                Price = prod.Price,
                AverageRating = prod.AverageRating,
                Colors = prod.Colors,
                ProductTags = prod.ProductTags,
                Sizes = prod.Sizes,
                //Images = prod.ProductImages,

            };

            return Ok(res);
        }

        [HttpPost]
        [Route("create_product")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CreateNewProduct()
        {
            return Ok();
        }
    }
}
