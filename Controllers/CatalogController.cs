using abibas_back.DTOs;
using abibas_back.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace abibas_back.Controllers
{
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
        public async Task<IActionResult> GetCatalogAsync([FromQuery] UserQueryParamsDTO dto)
        {
            IQueryable<ProductItem> query = _context.ProductItems
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(dto.Search))
            {
                query = query.Where(p => p.Title.ToLower().Contains(dto.Search.ToLower()));
            }

            if (dto.CurrentCategory != default)
            {
                query = query.Where(p => p.CurrentCategory == dto.CurrentCategory);
            }

            //if (dto.ProductTypes != default) 
                //query = query.Where(p => p.)

            var countItems = await query.CountAsync();
            var skipCount = (dto.Page - 1) * dto.Size;

            query = query
                .OrderBy(x => x.Id)
                .Skip(skipCount)
                .Take(dto.Size);

                //.Select(x => new ProductShortDTO
                //{
                //    Title = x.Title,
                //    ShortDescription = x.ShortDescription,
                //    Price = x.Price,
                //    ImageURL = x.ProductImages
                //                .OrderBy(img => img.Id)
                //                .Where(img => img.SortOrder == 1)
                //                .Select(img => img.URL)
                //                .FirstOrDefault(),
                //    ColorItems = x.Colors,
                //    Tags = x.ProductTags
                //})
                //.ToListAsync();

            return Ok(new
            {
                query,
                countItems,
                totalPages = (int)Math.Ceiling((double)countItems / dto.Size),
                currentPage = dto.Page,
                pageSize = dto.Size
            });
        }
    }
}
