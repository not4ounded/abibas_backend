using abibas_back.DTOs;
using abibas_back.Enums;
using abibas_back.Models;
using abibas_back.Services.Classes;
using abibas_back.Services.Extensions;
using abibas_back.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Swashbuckle.AspNetCore.Annotations;

namespace abibas_back.Controllers
{
    /// <summary>
    /// Контроллер заказов
    /// </summary>
    [ApiController]
    [Route("order")]
    public class OrderController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IOrderService _orderService;
        
        public OrderController(AppDbContext context, IOrderService orderService)
        {
            _context = context;
            _orderService = orderService;
        }

        /// <summary>
        /// Создание заказа
        /// </summary>
        /// <param name="dto">ДТО чекаут процесса</param>
        /// <param name="ct">Cancellation token</param>
        /// <returns></returns>
        [HttpPost]
        [Route("create_order")]
        [Authorize]
        [SwaggerOperation(Description = "Создание заказа")]
        public async Task<IActionResult> CreateOrderAsync([FromBody] CheckoutProcessDTO dto, CancellationToken ct = default)
        {
            var userId = User.GetUserId();

            if (userId <= 0)
                return Unauthorized("Сессия недействительна");

            var result = await _orderService.CreateOrderAsync(userId, dto, ct);

            if (!result.IsSuccess)
                return StatusCode(result.StatusCode ?? 400, new { result.Error });

            return Ok(new { Message = "Заказ успешно создан", OrderId = result.Value });
        }

        /// <summary>
        /// Удаление заказа
        /// </summary>
        /// <param name="orderId">Айди заказа</param>
        /// <param name="ct">Cancellation token</param>
        /// <returns></returns>
        [HttpDelete]
        [Route("remove_order/{orderId:long}")]
        [Authorize]
        [SwaggerOperation(Description = "Удаление заказа")]
        public async Task<IActionResult> RemoveOrderAsync([FromRoute] long orderId, CancellationToken ct = default)
        {
            var userId = User.GetUserId();

            if (userId <= 0)
                return Unauthorized("Сессия недействительна");

            var result = await _orderService.RemoveOrderAsync(userId, orderId, ct);

            if (!result.IsSuccess)
                StatusCode(result.StatusCode ?? 400, new { result.Error });

            return Ok(new { Message = "Заказ успешно удален", OrderId = orderId });
        }

        /// <summary>
        /// Получение активных заказовы
        /// </summary>
        /// <param name="ct">Cancellation token</param>
        /// <returns></returns>
        [HttpGet]
        [Route("get_active_orders")]
        [Authorize]
        [SwaggerOperation(Description = "Получение активных заказов")]
        public async Task<ActionResult<List<OrderItemDTO>>> GetActiveOrdersAsync(CancellationToken ct = default)
        {
            var userId = User.GetUserId();

            if (userId <= 0)
                return Unauthorized("Сессия недействительна");

            var orders = await _context.OrderItems.Where(o => o.UserItemId == userId)
                .OrderByDescending(o => o.CreatedAt)
                .AsNoTracking()
                .Select(s => new OrderItemDTO
                {
                    Id = s.Id,
                    UserItemId = s.UserItemId,
                    CreatedAt = s.CreatedAt,
                    Lines = s.Lines.Select(t => new OrderLineDTO
                    {
                        ProductItemId = t.ProductItemId,
                        Title = t.Title,
                        Price = t.Price,
                        Quantity = t.Quantity,
                        SelectedSize = t.SelectedSize,
                        SelectedColor = t.SelectedColor,
                        ImageUrl = t.ImageUrl
                    }).ToList(),
                    Payment = s.PaymentMethod != null ? new PaymentMethodDTO
                    {
                        Brand = s.PaymentMethod.Brand,
                        Last4 = s.PaymentMethod.Last4
                    } : null
                }).ToListAsync(ct);

            if (orders.Count == 0)
                return NotFound("У пользователя нет активных заказов");

            foreach (var o in orders)
                o.Status = OrderStatusResolver.Resolve(o.CreatedAt);

            var activeOrders = orders.Where(o => o.Status == OrderStatus.InProgress).ToList();

            if (activeOrders.Count == 0)
                return NotFound("У пользователя нет активных заказов");

            return Ok(activeOrders);
        }

        /// <summary>
        /// Получение всех заказов
        /// </summary>
        /// <param name="ct">Cancellation token</param>
        /// <returns></returns>
        [HttpGet]
        [Route("get_all_orders")]
        [Authorize]
        [SwaggerOperation(Description = "Получение всех заказов")]
        public async Task<ActionResult<List<OrderItemDTO>>> GetAllOrdersAsync(CancellationToken ct)
        {
            var userId = User.GetUserId();

            if (userId <= 0)
                return Unauthorized("Сессия недействительна");

            var allOrders = await _context.OrderItems
                .Where(u => u.UserItemId == userId)
                .OrderByDescending(o => o.CreatedAt)
                .AsNoTracking()
                .Select(i => new OrderItemDTO
                {
                    Id = i.Id,
                    UserItemId = i.UserItemId,
                    CreatedAt = i.CreatedAt,
                    Lines = i.Lines.Select(t => new OrderLineDTO
                    {
                        ProductItemId = t.ProductItemId,
                        Title = t.Title,
                        Price = t.Price,
                        Quantity = t.Quantity,
                        SelectedSize = t.SelectedSize,
                        SelectedColor = t.SelectedColor,
                        ImageUrl = t.ImageUrl
                    }).ToList(),
                    Payment = i.PaymentMethod != null ? new PaymentMethodDTO
                    {
                        Brand = i.PaymentMethod.Brand,
                        Last4 = i.PaymentMethod.Last4
                    } : null
                }).ToListAsync(ct);

            if (allOrders.Count == 0)
                return NotFound("У пользователя еще не было заказов");

            foreach (var o in allOrders)
                o.Status = OrderStatusResolver.Resolve(o.CreatedAt);

            return Ok(allOrders);
        }
    }
}
