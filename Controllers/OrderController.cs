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

        [HttpPost]
        [Route("create_order")]
        [Authorize]
        public async Task<IActionResult> CreateOrderAsync([FromBody] CreateOrderItemDTO dto)
        {
            var userTokenId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

            if (string.IsNullOrEmpty(userTokenId) || !long.TryParse(userTokenId, out var userId))
                return Unauthorized("Сессия недействительна");

            var dtoCart = dto.CartItems.Select(d => new CartItem
            {
                ProductItemId = d.ProductItemId,
                UserItemId = userId,
                SelectedColor = d.SelectedColor,
                SelectedSize = d.SelectedSize,
                Quantity = d.Quantity
            }).ToList();

            var orderExists = await _context.OrderItems.AnyAsync(o => o.UserItemId == userId
                                                                && dtoCart.Select(d => new CartItem
                                                                {
                                                                    ProductItemId = d.ProductItemId,
                                                                    SelectedColor = d.SelectedColor,
                                                                    SelectedSize = d.SelectedSize,
                                                                    Quantity = d.Quantity
                                                                }).ToList() == o.CartItems.Select(d => new CartItem
                                                                {
                                                                    ProductItemId = d.ProductItemId,
                                                                    SelectedColor = d.SelectedColor,
                                                                    SelectedSize = d.SelectedSize,
                                                                    Quantity = d.Quantity
                                                                }).ToList());

            if (orderExists)
                return BadRequest("Заказ уже создан");

            var orderItem = new OrderItem
            {
                UserItemId = userId,
                CartItems = dtoCart
            };

            await _context.OrderItems.AddAsync(orderItem);
            await _context.SaveChangesAsync();

            return Ok("Заказ успешно создан");
        }

        [HttpGet]
        [Route("get_active_orders")]
        [Authorize]
        public async Task<ActionResult<OrderItemDTO>> GetActiveOrdersAsync()
        {
            var userTokenId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

            if (string.IsNullOrEmpty(userTokenId) || !long.TryParse(userTokenId, out var userId))
                return Unauthorized("Сессия недействительна");

            var orders = await _context.OrderItems.Where(o => o.UserItemId == userId).ToListAsync();

            if (orders is null || orders.Count == 0)
                return NotFound("У пользователя нет активных заказов");

            return Ok(orders);
        }

        [HttpGet]
        [Route("get_all_orders")]
        [Authorize]
        public async Task<ActionResult<OrderItemDTO>> GetAllOrdersAsync()
        {
            var userTokenId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

            if (string.IsNullOrEmpty(userTokenId) || !long.TryParse(userTokenId, out var userId))
                return Unauthorized("Сессия недействительна");



            return Ok();
        }
    }
}
