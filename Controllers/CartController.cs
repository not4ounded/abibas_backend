using abibas_back.DTOs;
using abibas_back.Enums;
using abibas_back.Models;
using Humanizer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.EntityFrameworkCore;
using Swashbuckle.AspNetCore.Annotations;
using System.Security.Claims;

namespace abibas_back.Controllers
{
    [ApiController]
    [Route("cart")]
    public class CartController : ControllerBase
    {
        private readonly AppDbContext _context;

        public CartController(AppDbContext context)
        {
            _context = context;
        }

        [HttpPost]
        [Route("add_item")]
        [Authorize]
        [SwaggerOperation(Description = "Добавление товара в корзину (JWT)")]
        public async Task<IActionResult> AddToCartAsync([FromBody] AddToCartDTO dto)
        {
            var userTokenId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

            if (dto.Quantity <= 0)
                return BadRequest("Количество не может быть меньше 1");

            if (string.IsNullOrEmpty(userTokenId) || !long.TryParse(userTokenId, out var userId))
                return Unauthorized("Сессия недействительна");

            var user = await _context.UserItems.FirstOrDefaultAsync(x => x.Id == userId);

            if (user is null)
                return Unauthorized("Пользователь не найден");

            var prod = await _context.ProductItems
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == dto.ProductItemId);
            
            if (prod is null)
                return NotFound("Продукт не найден");

            if (!prod.ProductSizes.Any(s => s == dto.Size) || prod.ProductColor != dto.Color)
                return NotFound("Такого размера или цвета в выбранном продукте нет");

            if (dto.Quantity > prod.StockQuantity)
                return BadRequest("Не хватает товара на складе");

            bool isProductInCartExists = await _context.CartItems
                .AnyAsync(p => p.ProductItemId == dto.ProductItemId 
                            && p.UserItemId == userId
                            && p.SelectedSize == dto.Size
                            && p.SelectedColor == dto.Color);

            if (isProductInCartExists)
                return BadRequest("Продукт уже добавлен в корзину");

            var cartItem = new CartItem
            {
                UserItemId = userId,
                UserItem = user,
                ProductItemId = dto.ProductItemId,
                Quantity = dto.Quantity,
                SelectedSize = dto.Size,
                SelectedColor = dto.Color
            };

            await _context.CartItems.AddAsync(cartItem);
            await _context.SaveChangesAsync();

            return Ok(new { Message = "Продукт успешно добавлен в корзину"});
        }

        [HttpDelete]
        [Route("remove_item/{cartItemId:long}")]
        [SwaggerOperation(Description = "Удаление товара из корзины (JWT)")]
        [Authorize]
        public async Task<IActionResult> RemoveFromCartAsync([FromRoute] long cartItemId)
        {
            var userTokenId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

            if (string.IsNullOrEmpty(userTokenId) || !long.TryParse(userTokenId, out var userId))
                return Unauthorized("Сессия недействительна");

            var cartItem = await _context.CartItems
                .Include(p => p.ProductItem)
                .Include(u => u.UserItem)
                .FirstOrDefaultAsync(c => c.Id == cartItemId && c.UserItemId == userId);

            if (cartItem == null)
                return NotFound("Продукт не найден в корзине");
            else
            {
                cartItem.UserItem = null;
                cartItem.ProductItem = null;
            }

            _context.CartItems.Remove(cartItem);
            await _context.SaveChangesAsync();

            return Ok(new { Message = "Продукт успешно удален из корзины" });
        }

        [HttpPatch]
        [Route("update_cart")]
        [SwaggerOperation(Description = "Обновление количества определенных товаров в корзине (JWT)")]
        [Authorize]
        public async Task<IActionResult> UpdateCartAsync([FromBody] UpdateCartItemDTO dto)
        {
            var userTokenId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

            if (string.IsNullOrEmpty(userTokenId) || !long.TryParse(userTokenId, out var userId))
                return Unauthorized("Сессия недействительна");

            var userCart = await _context.CartItems
                .Where(c => c.UserItemId == userId)
                .ToListAsync();

            if (userCart.Count == 0)
                return BadRequest("Нет продуктов в корзине");

            var stocks = await _context.ProductItems
                .Where(p => userCart.Select(c => c.ProductItemId).Contains(p.Id))
                .Select(a => new { a.Id, a.StockQuantity })
                .ToDictionaryAsync(d => d.Id, l => l.StockQuantity);

            if (dto.QuantityChanges.Count == 0)
                return BadRequest("Список изменений пуст");

            if (dto.QuantityChanges.Any(q => q.NewQuantity <= 0))
                return BadRequest("Количество не может быть меньше 1");

            if (dto.QuantityChanges.Select(q => q.CartItemId).Distinct().Count() != dto.QuantityChanges.Count)
                return BadRequest("Список изменений содержит дубликаты CartItemId");

            var cartById = userCart.ToDictionary(c => c.Id);
            foreach (var ch in dto.QuantityChanges)
            {
                if (!cartById.TryGetValue(ch.CartItemId, out var cartItem))
                    return BadRequest($"Продукт с CartItemId {ch.CartItemId} не найден в корзине");
                if (!stocks.TryGetValue(cartItem.ProductItemId, out var stockQuantity))
                    return BadRequest($"Продукт с ProductItemId {cartItem.ProductItemId} не найден на складе");
                if (ch.NewQuantity > stockQuantity)
                    return BadRequest($"Недостаточно товара на складе для {ch.CartItemId}");

                cartItem.Quantity = ch.NewQuantity;
            }

            await _context.SaveChangesAsync();
            return Ok(new { Message = "Изменения в корзине успешно сохранены" });
        }

        [HttpGet]
        [Route("get_cart")]
        [Authorize]
        [SwaggerOperation(Description = "Получение содержимого корзины (JWT)")]
        public async Task<ActionResult<CartResponseDTO>> GetCartAsync()
        {
            var userTokenId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

            if (string.IsNullOrEmpty(userTokenId) || !long.TryParse(userTokenId, out var userId))
                return Unauthorized("Сессия недействительна");

            if (!await _context.CartItems.AnyAsync(u => u.UserItemId == userId))
                return NotFound("У пользователя нет вещей в корзине");

            var userCart = await _context.CartItems
                .Include(p => p.ProductItem)
                .Include(u => u.UserItem)
                .Where(i => i.UserItemId == userId)
                .Select(x => new CartItemDTO
                {
                    CartItemId = x.Id,
                    UserItemId = userId,
                    ProductItemId = x.ProductItemId,
                    Title = x.ProductItem.Title,
                    Price = x.ProductItem.Price,
                    Quantity = x.Quantity,
                    SelectedSize = x.SelectedSize,
                    SelectedColor = x.SelectedColor,
                    ImageUrl = x.ProductItem.ProductImages
                                .Where(i => i.SortOrder == 1)
                                .Select(u => u.URL)
                                .FirstOrDefault(),
                    InStock = x.ProductItem.StockQuantity > 0 ? true : false
                }).ToListAsync();

            var CartResponse = new CartResponseDTO
            {
                CartItems = userCart
            };
            return Ok(new { Message = "Корзина получена", CartResponse });
        }
    }
}
