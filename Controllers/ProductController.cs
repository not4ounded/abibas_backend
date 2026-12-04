using abibas_back.DTOs;
using abibas_back.Enums;
using abibas_back.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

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

        /// <summary>
        /// получение списка продуктов
        /// </summary>
        /// <param name="page">страница</param>
        /// <param name="size">размер (по умолч. 18)</param>
        /// <returns></returns>
        [HttpGet]
        [Route("get_items")]
        public async Task<ActionResult<List<ProductShortDTO>>> GetItemsAsync(
            [FromQuery][Range(1, int.MaxValue)] int page = 1,
            [FromQuery][Range(1, 20)] int size = 18
            )
        {
            var countItems = await _context.ProductItems.CountAsync();
            var skipCount = (page - 1) * size;

            var items = await _context.ProductItems
                .OrderBy(x => x.Id)
                .Skip(skipCount)
                .Take(size)
                .Select(x => new ProductShortDTO
                {
                    Title = x.Title,
                    ShortDescription = x.ShortDescription,
                    Price = x.Price,
                    ImageURL = x.ProductImages
                                .OrderBy(img => img.Id)
                                .Where(img => img.SortOrder == 1)
                                .Select(img => img.URL)
                                .FirstOrDefault(),
                    ColorItems = x.Colors,
                    Tags = x.ProductTags
                })
                .ToListAsync();

            return Ok(new
            {
                items,
                countItems,
                totalPages = (int)Math.Ceiling((double)countItems / page),
                currentPage = page,
                pageSize = size
            });
        }

        [HttpGet]
        [Route("{productId:long}")]
        public async Task<ActionResult<ProductDetailDTO>> GetProductByIdAsync([FromRoute] long productId)
        {
            var prod = await _context.ProductItems.AsNoTracking().FirstOrDefaultAsync(i => i.Id == productId);

            if (prod == null) 
                return NotFound("Продукт не найден");

            var res = new ProductDetailDTO
            {
                Id = prod.Id,
                Title = prod.Title,
                Description = prod.Description,
                ShortDescription = prod.ShortDescription,
                Price = prod.Price,
                AverageRating = prod.AverageRating,
                IsFreeShipping = prod.IsFreeShipping,
                IsFreeShippingAndReturns = prod.IsFreeShippingAndReturns,
                Colors = prod.Colors,
                ProductTags = prod.ProductTags,
                Sizes = prod.Sizes,
                Images = await _context.ProductImages
                        .Where(i => i.ProductItemId == productId)
                        .AsNoTracking()
                        .Select(i => new ProductImageDTO { URL = i.URL, Caption = i.Caption, SortOrder = i.SortOrder }).ToListAsync(),
                TechnicalDetails = await _context.TechnicalDetailItems
                        .Where(i => i.ProductItemId == productId)
                        .AsNoTracking()
                        .Select(i => new TechnicalDetailDTO { Name = i.Name, Value = i.Value }).ToListAsync()
            };

            return Ok(res);
        }

        [HttpPost]
        [Route("create_product")]
        [Authorize(Roles = nameof(RoleStatus.AdminRole))]
        public async Task<IActionResult> CreateNewProductAsync([FromBody] ProductDetailDTO dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Title))
                return BadRequest("Название не может быть пустым");
            
            var title = dto.Title.Trim();

            bool exists = await _context.ProductItems.AnyAsync(i => i.Title == title);

            if (exists)
                return BadRequest("Продукт с таким названием уже существует");

            if (dto.Quantity <= 0 || dto.Price <= 0)
                return BadRequest("Неверный формат числовых данных (<=0)");

            var newProd = new ProductItem
            {
                Title = dto.Title,
                Description = dto.Description,
                ShortDescription = dto.ShortDescription,
                AverageRating = dto.AverageRating,
                Price = dto.Price,
                IsFreeShipping = dto.IsFreeShipping,
                IsFreeShippingAndReturns = dto.IsFreeShippingAndReturns,
                Colors = dto.Colors,
                ProductTags = dto.ProductTags,
                Sizes = dto.Sizes
            };

            List<ProductImage> images = new();
            foreach (var item in dto.Images)
            {
                var newProdImg = new ProductImage
                {
                    URL = item.URL,
                    SortOrder = item.SortOrder,
                    Caption = item.Caption
                };
                images.Add(newProdImg);
            }

            List<TechnicalDetailItem> techDetails = new();
            foreach (var item in dto.TechnicalDetails)
            {
                var newProdTechDetails = new TechnicalDetailItem
                {
                    Name = item.Name,
                    Value = item.Value,
                    SortOrder = item.SortOrder,
                };
                techDetails.Add(newProdTechDetails);
            }

            await _context.ProductItems.AddAsync(newProd);
            newProd.ProductImages = images;
            newProd.TechnicalDetails = techDetails;
            await _context.SaveChangesAsync();

            return Ok("Продукт успешно создан");
        }

        [HttpPut]
        [Route("update_product")]
        [Authorize(Roles = nameof(RoleStatus.AdminRole))]
        public async Task<IActionResult> UpdateProductAsync([FromBody] ProductDetailDTO dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Title))
                return BadRequest("Название не может быть пустым");

            var title = dto.Title.Trim();

            var prod = await _context.ProductItems.FirstOrDefaultAsync(i => i.Id == dto.Id);

            if (dto.Quantity <= 0 || dto.Price <= 0)
                return BadRequest("Неверный формат числовых данных (<=0)");

            prod.Title = dto.Title;
            prod.ShortDescription = dto.ShortDescription;

            return Ok();
        }

        [HttpDelete]
        [Route("delete_product")]
        [Authorize(Roles = nameof(RoleStatus.AdminRole))]
        public async Task<IActionResult> RemoveProductAsync([FromQuery] long productId)
        {
            var prod = await _context.ProductItems
                .Include(o => o.ProductImages)
                .Include(o => o.TechnicalDetails)
                .FirstOrDefaultAsync(p => p.Id == productId);

            if (prod is null || prod.ProductImages is null || prod.TechnicalDetails is null)
                return NotFound("Продукт не найден");

            _context.ProductImages.RemoveRange(prod.ProductImages);
            _context.TechnicalDetailItems.RemoveRange(prod.TechnicalDetails);
            _context.ProductItems.Remove(prod);

            await _context.SaveChangesAsync();

            return Ok();
        }
    }
}
