using abibas_back.DTOs;
using abibas_back.Models;
using abibas_back.Services.Classes;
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

            if (dto.QuantityChanges is null || dto.QuantityChanges.Count == 0)
                return Ok();

            var orderExists = await _context.OrderItems.AnyAsync(o => o.UserItemId == userId
                                                                && o.CartItems != null && o.CartItems.Count != 0

            if (orderExists)
                return BadRequest("Заказ уже создан");

            var orderItem = new OrderItem
            {
                UserItemId = userId,
                Status = Enums.OrderStatus.InProgress,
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

            var orders = await _context.OrderItems.Where(o => o.UserItemId == userId 
                && OrderStatusResolver.Resolve(o.CreatedAt) == Enums.OrderStatus.InProgress)
                .Include(u => u.UserItem)
                .ToListAsync();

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

            var allOrders = await _context.OrderItems
                .AsNoTracking()
                .Where(u => u.UserItemId == userId)
                .Include(u => u.UserItem)
                .Select(i => new OrderItemDTO
                {
                    UserItemId = i.UserItemId,
                    Status = OrderStatusResolver.Resolve(i.CreatedAt),
                    CartItems = i.CartItems.Select(t => new CartItemDTO
                    {
                        UserItemId = t.UserItemId,
                        ProductItemId = t.ProductItemId,
                        Quantity = t.Quantity,
                        SelectedSize = t.SelectedSize,
                        SelectedColor = t.SelectedColor,
                    }).ToList()
                }).ToListAsync();

            if (allOrders is null || allOrders.Count == 0)
                return NotFound("У вас еще не было заказов");

            return Ok(allOrders);
        }
    }
}
