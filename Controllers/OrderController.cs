using abibas_back.DTOs;
using abibas_back.Models;
using abibas_back.Services.Classes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Swashbuckle.AspNetCore.Annotations;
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
        [SwaggerOperation(Summary = "Создает заказ. (Поля заполнять только при изменении в Cart Page!)",
                        Description = "Формат: { \"Item1\": 1, \"Item2\": 1}. " +
            "Где \"Item1\" - ID продукта, \"Item2\" - его измененное количество")]
        public async Task<IActionResult> CreateOrderAsync([FromBody] CreateOrderItemDTO dto)
        {
            var userTokenId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

            if (string.IsNullOrEmpty(userTokenId) || !long.TryParse(userTokenId, out var userId))
                return Unauthorized("Сессия недействительна");

            var orderExists = await _context.OrderItems.AnyAsync(o => o.UserItemId == userId
                                                                && o.CartItems != null && o.CartItems.Count != 0);

            if (orderExists)
                return BadRequest("Заказ уже создан");

            List<CartItem> userCart = new();
            if (dto.QuantityChanges is null || dto.QuantityChanges.Count == 0)
            {
                userCart = await _context.CartItems
                .Where(c => c.UserItemId == userId)
                .Include(u => u.UserItem)
                .Include(p => p.ProductItem)
                .Select(o => new CartItem
                {
                    UserItemId = o.Id,
                    Quantity = o.Quantity,
                    SelectedSize = o.SelectedSize,
                    SelectedColor = o.SelectedColor,
                    ProductItemId = o.ProductItemId
                }).ToListAsync();
            }
            else
            {
                userCart = await _context.CartItems
                .Where(c => c.UserItemId == userId)
                .Where(d => dto.QuantityChanges.Any(s => s.Item1 == d.ProductItemId))
                .Include(u => u.UserItem)
                .Include(p => p.ProductItem)
                .Select(o => new CartItem
                {
                    UserItemId = userId,
                    Quantity = Convert.ToInt32(dto.QuantityChanges
                                    .Where(q => q.Item1 == o.ProductItemId)
                                    .Select(e => e.Item2)),
                    SelectedSize = o.SelectedSize,
                    SelectedColor = o.SelectedColor,
                    ProductItemId = o.ProductItemId
                }).ToListAsync();
            }

            var orderItem = new OrderItem
            {
                UserItemId = userId,
                Status = Enums.OrderStatus.InProgress,
                CartItems = userCart 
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

            var orders = await _context.OrderItems.Where(o => o.UserItemId == userId)
                .Include(u => u.UserItem)
                .AsNoTracking()
                .Select(s => new OrderItemDTO
                {
                    Id = s.Id,
                    UserItemId = s.UserItemId,
                    Status = OrderStatusResolver.Resolve(s.CreatedAt),
                    CreatedAt = s.CreatedAt,
                    CartItems = s.CartItems.Select(t => new CartItemDTO
                    {
                        UserItemId = t.UserItemId,
                        ProductItemId = t.ProductItemId,
                        Quantity = t.Quantity,
                        SelectedSize = t.SelectedSize,
                        SelectedColor = t.SelectedColor,
                    }).ToList()
                }).ToListAsync();

            if (orders is null || orders.Count == 0)
                return NotFound("У пользователя нет заказов");

            var activeOrders = orders
                .Where(o => OrderStatusResolver.Resolve(o.CreatedAt) == Enums.OrderStatus.InProgress).ToList();
            
            if (activeOrders is null || activeOrders.Count == 0)
                return NotFound("У пользователя нет активных заказов");

            return Ok(activeOrders);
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
                    Id = i.Id,
                    UserItemId = i.UserItemId,
                    Status = OrderStatusResolver.Resolve(i.CreatedAt),
                    CreatedAt = i.CreatedAt,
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
