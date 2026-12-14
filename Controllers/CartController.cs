using abibas_back.DTOs;
using abibas_back.Enums;
using abibas_back.Models;
using Humanizer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.EntityFrameworkCore;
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
        [Route("remove_item")]
        [Authorize]
        public async Task<IActionResult> RemoveFromCartAsync([FromBody] RemoveFromCartDTO dto)
        {
            var userTokenId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

            if (string.IsNullOrEmpty(userTokenId) || !long.TryParse(userTokenId, out var userId))
                return Unauthorized("Сессия недействительна");

            var cartItem = await _context.CartItems
                .Include(p => p.ProductItem)
                .Include(u => u.UserItem)
                .FirstOrDefaultAsync(c => c.Id == dto.CartItemId && c.UserItemId == userId);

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
        [Authorize]
        public async Task<IActionResult> UpdateCartAsync([FromBody] UpdateCartItemDTO dto)
        {
            var userTokenId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

            if (string.IsNullOrEmpty(userTokenId) || !long.TryParse(userTokenId, out var userId))
                return Unauthorized("Сессия недействительна");

            var cartItems = await _context.CartItems
                .Include(s => s.ProductItem)
                .Where(c => c.UserItemId == userId)
                .ToListAsync();

            if (dto.QuantityChanges.Count == 0)
                return BadRequest("Список изменений пуст");

            if (dto.QuantityChanges.Any(q => q.Item2 <= 0))
                return BadRequest("Количество не может быть меньше 1");

            if (dto.QuantityChanges.Any(p => p.Item2 > cartItems.Select(q => q.ProductItem.StockQuantity).FirstOrDefault()))
                return BadRequest("Не хватает товара на складе");

            try
            {
                cartItems
                .ForEach(i => i.Quantity = dto.QuantityChanges.First(q => q.Item1 == i.Id).Item2);
            }
            catch (NullReferenceException)
            {
                return BadRequest("Некорректные данные для обновления корзины");
            }

            await _context.SaveChangesAsync();
            return Ok(new { Message = "Изменения в корзине успешно сохранены" });
        }

        [HttpGet]
        [Route("get_cart")]
        [Authorize]
        public async Task<ActionResult<CartResponseDTO>> GetCartByIdAsync()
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
                    Quantity = x.Quantity,
                    SelectedSize = x.SelectedSize,
                    SelectedColor = x.SelectedColor,
                }).ToListAsync();

            var CartResponse = new CartResponseDTO
            {
                CartItems = userCart
            };
            return Ok(new { Message = "Корзина получена", CartResponse });
        }
    }
}
