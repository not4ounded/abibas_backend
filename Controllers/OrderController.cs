using abibas_back.DTOs;
using abibas_back.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace abibas_back.Controllers
{
    [ApiController]
    [Route("order")]
    public class OrderController : ControllerBase
    {
        private readonly AppDbContext _context;
        
        public OrderController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        [Route("get_order")]
        [Authorize]
        public async Task<ActionResult<CartItemDTO>> GetCartAsync()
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
                    UserItemId = userId,
                    ProductItemId = x.ProductItemId,
                    Quantity = x.Quantity,
                    SelectedSize = x.SelectedSize,
                    SelectedColor = x.SelectedColor,
                }).ToListAsync();

            var orderResponse = new OrderItemDTO
            {
                CartItems = userCart
            };
            return Ok(orderResponse);
        } 
    }
}
