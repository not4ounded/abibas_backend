using abibas_back.DTOs;
using abibas_back.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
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

            if (string.IsNullOrEmpty(userTokenId) || !long.TryParse(userTokenId, out var userId))
                return Unauthorized("Сессия недействительна");

            bool isProductExists = await _context.ProductItems.AnyAsync(p => p.Id == dto.ProductId);
            
            if (!isProductExists)
                return NotFound("Продукт не найден");

            bool isProductInCartExists = await _context.CartItems
                .AnyAsync(p => p.ProductItemId == dto.ProductId 
                            && p.UserItemId == userId
                            && p.SelectedSize == dto.Size
                            && p.SelectedColor == dto.Color);

            if (isProductInCartExists)
                return BadRequest("Продукт уже добавлен в корзину");

            var cartItem = new CartItem
            {
                UserItemId = userId,
                ProductItemId = dto.ProductId,
                Quantity = dto.Quantity,
                SelectedSize = dto.Size,
                SelectedColor = dto.Color
            };

            await _context.CartItems.AddAsync(cartItem);
            await _context.SaveChangesAsync();

            return Ok("Продукт успешно добавлен в корзину");
        }

        [HttpDelete]
        [Route("remove_item")]
        [Authorize]
        public async Task<IActionResult> RemoveFromCartAsync([FromBody] RemoveFromCartDTO dto)
        {
            var userTokenId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

            if (string.IsNullOrEmpty(userTokenId) || !long.TryParse(userTokenId, out var userId))
                return Unauthorized("Сессия недействительна");

            bool isProductExists = await _context.CartItems
                .AnyAsync(p => p.Id == dto.CartItemId
                          && p.SelectedSize == dto.SelectedSize
                          && p.SelectedColor == dto.SelectedColor);

            if (!isProductExists)
                return NotFound("Продукт не найден");

            var cartItem = await _context.CartItems
                .Include(p => p.ProductItem)
                .Include(u => u.UserItem)
                .FirstOrDefaultAsync(c => c.ProductItemId == dto.CartItemId && c.UserItemId == userId);

            if (cartItem == null)
                return NotFound("Продукт не найден в корзине");
            else
            {
                cartItem.UserItem = null;
                cartItem.ProductItem = null;
            }

            _context.CartItems.Remove(cartItem);
            await _context.SaveChangesAsync();

            return Ok("Продукт успешно удален из корзины");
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
            return Ok(CartResponse);
        }
    }
}
