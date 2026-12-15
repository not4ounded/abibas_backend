using abibas_back.DTOs;
using abibas_back.Enums;
using abibas_back.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Swashbuckle.AspNetCore.Annotations;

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
        /// Поиск по айди
        /// </summary>
        /// <param name="productId">айди продукта</param>
        /// <returns></returns>
        [HttpGet]
        [Route("get_product/{productId:long}")]
        [SwaggerOperation(Description = "Получение информации о продукте (JWT)")]
        public async Task<ActionResult<ProductDetailDTO>> GetProductByIdAsync([FromRoute] long productId)
        {
            var prod = await _context.ProductItems.AsNoTracking().FirstOrDefaultAsync(i => i.Id == productId);
            var prodImages = await _context.ProductImages
                        .Where(i => i.ProductItemId == productId)
                        .AsNoTracking()
                        .Select(i => new ProductImageDTO { URL = i.URL, Caption = i.Caption, SortOrder = i.SortOrder }).ToListAsync();
            var prodTechDetails = await _context.TechnicalDetailItems
                        .Where(i => i.ProductItemId == productId)
                        .AsNoTracking()
                        .Select(i => new TechnicalDetailDTO { Name = i.Name, Value = i.Value, SortOrder = i.SortOrder }).ToListAsync();

            if (prod is null) 
                return NotFound("Продукт не найден");

            if (prodImages is null)
                return NotFound("Изображения для продукта не найдены");

            if (prodTechDetails is null)
                prodTechDetails = new List<TechnicalDetailDTO>();

            var res = new ProductDetailDTO
            {
                Title = prod.Title,
                Description = prod.Description,
                ShortDescription = prod.ShortDescription,
                StockQuantity = prod.StockQuantity,
                Price = prod.Price,
                AverageRating = prod.AverageRating,
                IsFreeShipping = prod.IsFreeShipping,
                IsFreeShippingAndReturns = prod.IsFreeShippingAndReturns,
                Color = prod.ProductColor,
                ProductTypes = prod.ProductTypes,
                ProductTags = prod.ProductTags,
                CurrentCategory = prod.CurrentCategory,
                Sizes = prod.ProductSizes,
                Images = prodImages,
                TechnicalDetails = prodTechDetails
            };

            return Ok(new { Message = $"ProductId: {productId}", Data = res });
        }

        /// <summary>
        /// Создание продукта
        /// </summary>
        /// <param name="dto">DTO нового продукта</param>
        /// <returns></returns>
        [HttpPost]
        [Route("create_product")]
        [Authorize(Roles = nameof(RoleStatus.AdminRole))]
        [SwaggerOperation(Description = "Создание нового продукта (JWT admin)")]
        public async Task<IActionResult> CreateNewProductAsync([FromBody] CreateProductDTO dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Title))
                return BadRequest("Название не может быть пустым");
            
            var title = dto.Title.Trim();

            if (dto.Price <= 0)
                return BadRequest("Неверный ввод (price<=0)");

            if (dto.StockQuantity <= 0)
                return BadRequest("При создании на складе должен быть хотя бы один товар");

            if (dto.AverageRating < 0 || dto.AverageRating > 5)
                return BadRequest("Рейтинг должен быть в диапазоне 0-5");

            if (dto.Images is null || dto.Images.Count == 0)
                return BadRequest("Должна быть минимум одна фотография");

            if (dto.IsFreeShipping == true && dto.IsFreeShippingAndReturns == true)
                return BadRequest("Невозможно выбрать одновременно несколько типов доставки \n" +
                    "Один из трех: платный, бесплатный (без возврата), бесплатный (с возвратом)");

            bool exists = await _context.ProductItems.AnyAsync(i => i.Title == title);

            if (exists)
                return BadRequest("Продукт с таким названием уже существует");

            var newProd = new ProductItem
            {
                Title = dto.Title,
                Description = dto.Description,
                ShortDescription = dto.ShortDescription,
                AverageRating = dto.AverageRating,
                Price = dto.Price,
                StockQuantity = dto.StockQuantity,
                IsFreeShipping = dto.IsFreeShipping,
                IsFreeShippingAndReturns = dto.IsFreeShippingAndReturns,
                ProductColor = dto.Color,
                ProductTypes = dto.ProductTypes,
                ProductTags = dto.ProductTags,
                CurrentCategory = dto.CurrentCategory,
                ProductSizes = dto.Sizes
            };

            var images = dto.Images.Select(i => new ProductImage
            {
                URL = i.URL,
                Caption = i.Caption,
                SortOrder = i.SortOrder
            }).ToList();

            var techDetails = dto.TechnicalDetails.Select(t => new TechnicalDetailItem
            {
                Name = t.Name,
                Value = t.Value,
                SortOrder = t.SortOrder
            }).ToList();

            newProd.ProductImages = images;
            newProd.TechnicalDetails = techDetails;
            await _context.ProductItems.AddAsync(newProd);
            await _context.SaveChangesAsync();

            return Ok(new { Message = "Продукт успешно создан" });
        }

        /// <summary>
        /// обновление продукта
        /// </summary>
        /// <param name="dto">DTO продукта</param>
        /// <returns></returns>
        [HttpPut]
        [Route("update_product/{productId:long}")]
        [Authorize(Roles = nameof(RoleStatus.AdminRole))]
        [SwaggerOperation(Description = "Обновление информации о продукте (JWT admin)")]
        public async Task<IActionResult> UpdateProductAsync([FromRoute] long productId, [FromBody] ProductDetailDTO dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Title))
                return BadRequest("Название не может быть пустым");

            var title = dto.Title.Trim();

            if (dto.Price <= 0)
                return BadRequest("Неверный ввод (price<=0)");

            if (dto.StockQuantity <= 0)
                return BadRequest("При создании на складе должен быть хотя бы один товар");

            if (dto.AverageRating < 0 || dto.AverageRating > 5)
                return BadRequest("Рейтинг должен быть в диапазоне 0-5");

            if (dto.Images is null || dto.Images.Count == 0)
                return BadRequest("Должна быть минимум одна фотография");

            var prod = await _context.ProductItems
                .Include(i => i.ProductImages)
                .Include(t => t.TechnicalDetails)
                .FirstOrDefaultAsync(i => i.Id == productId);

            if (prod is null)
                return NotFound("Продукт не найден");

            prod.Title = title;
            prod.Description = dto.Description;
            prod.ShortDescription = dto.ShortDescription;
            prod.Price = dto.Price;
            prod.StockQuantity = dto.StockQuantity;
            prod.AverageRating = dto.AverageRating;
            prod.IsFreeShipping = dto.IsFreeShipping;
            prod.IsFreeShippingAndReturns = dto.IsFreeShippingAndReturns;
            prod.ProductColor = dto.Color;
            prod.ProductTypes = dto.ProductTypes;
            prod.ProductTags = dto.ProductTags;
            prod.CurrentCategory = dto.CurrentCategory;
            prod.ProductSizes = dto.Sizes;

            _context.ProductImages.RemoveRange(prod.ProductImages);
            _context.TechnicalDetailItems.RemoveRange(prod.TechnicalDetails);

            var Images = dto.Images.Select(i => new ProductImage
            {
                ProductItemId = prod.Id,
                URL = i.URL,
                Caption = i.Caption,
                SortOrder = i.SortOrder
            }).ToList();

            var TechDetails = dto.TechnicalDetails.Select(t => new TechnicalDetailItem
            {
                ProductItemId = prod.Id,
                Name = t.Name,
                Value = t.Value,
                SortOrder = t.SortOrder
            }).ToList();

            prod.ProductImages = Images;
            prod.TechnicalDetails = TechDetails;

            await _context.SaveChangesAsync();

            return Ok(new { Message = "Продукт успешно обновлен" });
        }

        /// <summary>
        /// удаление продукта
        /// </summary>
        /// <param name="productId">айди продукта</param>
        /// <returns></returns>
        [HttpDelete]
        [Route("delete_product/{productId:long}")]
        [Authorize(Roles = nameof(RoleStatus.AdminRole))]
        [SwaggerOperation(Description = "Удаление продукта (JWT admin)")]
        public async Task<IActionResult> RemoveProductAsync([FromRoute] long productId)
        {
            var prod = await _context.ProductItems
                .Include(o => o.ProductImages)
                .Include(o => o.TechnicalDetails)
                .FirstOrDefaultAsync(p => p.Id == productId);

            if (prod is null)
                return NotFound("Продукт не найден");

            _context.ProductImages.RemoveRange(prod.ProductImages);
            _context.TechnicalDetailItems.RemoveRange(prod.TechnicalDetails);
            _context.ProductItems.Remove(prod);

            await _context.SaveChangesAsync();

            return Ok(new { Message = "Продукт успешно удален" });
        }
    }
}
