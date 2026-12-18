using abibas_back.DTOs;
using abibas_back.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.CodeAnalysis;
using Microsoft.EntityFrameworkCore;
using Swashbuckle.AspNetCore.Annotations;

namespace abibas_back.Controllers
{
    /// <summary>
    /// Контроллер каталога
    /// </summary>
    [ApiController]
    [Route("catalog")]
    public class CatalogController : ControllerBase
    {
        private readonly AppDbContext _context;
        public CatalogController(AppDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// получение каталога
        /// </summary>
        /// <param name="dto">Query DTO параметров</param>
        /// <returns></returns>
        [HttpGet]
        [SwaggerOperation(Description = "Получение каталога")]
        public async Task<IActionResult> GetCatalogAsync([FromQuery] UserQueryParamsDTO dto)
        {
            IQueryable<ProductItem> query = _context.ProductItems
                .AsNoTracking()
                .AsQueryable();

            if (dto.CurrentCategory != default)
                query = query.Where(p => p.CurrentCategory == dto.CurrentCategory);

            if (dto.CurrentType != default)
                query = query.Where(p => p.ProductTypes.Any(t => t == dto.CurrentType));

            if (dto.CurrentSize != default)
                query = query.Where(s => s.ProductSizes.Any(s => s == dto.CurrentSize));

            if (dto.MinPrice >= 0 && dto.MaxPrice >= dto.MinPrice)
                query = query.Where(p => p.Price <= dto.MaxPrice && p.Price >= dto.MinPrice);

            var queryDto = query.Select(x => new ProductShortDTO
            {
                Id = x.Id,
                Title = x.Title,
                ShortDescription = x.ShortDescription,
                Price = x.Price,
                ImageURL = x.ProductImages
                            .OrderBy(s => s.SortOrder)
                            .Where(y => y.ProductItemId == x.Id)
                            .Select(z => z.URL).FirstOrDefault(),
                ColorItem = x.ProductColor,
                Tags = x.ProductTags
            }).ToList();

            if (!string.IsNullOrWhiteSpace(dto.Search))
            {
                var searchLower = dto.Search.Trim().ToLower();
                queryDto = queryDto
                    .Where(x => x.Title.Trim().ToLower().Contains(searchLower))
                    .ToList();
            }

            var countItems = await query.CountAsync();
            var skipCount = (dto.Page - 1) * dto.Size;

            var catalogDto = queryDto
                .OrderBy(x => x.Title)
                .Skip(skipCount)
                .Take(dto.Size)
                .ToList();

            return Ok(new
            {
                catalogDto,
                countItems,
                totalPages = (int)Math.Ceiling((double)countItems / dto.Size),
                currentPage = dto.Page,
                pageSize = dto.Size
            });
        }
    }
}
