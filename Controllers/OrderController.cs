using abibas_back.DTOs;
using abibas_back.Enums;
using abibas_back.Models;
using abibas_back.Services.Classes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Swashbuckle.AspNetCore.Annotations;
using System.Security.Claims;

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
        
        public OrderController(AppDbContext context)
        {
            _context = context;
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
            var userTokenId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

            if (string.IsNullOrEmpty(userTokenId) || !long.TryParse(userTokenId, out var userId))
                return Unauthorized("Сессия недействительна");

            if (!Enum.IsDefined(typeof(DeliveryType), dto.Delivery) || dto.Delivery == default)
                return BadRequest("Не выбран тип доставки");

            var lines = await _context.CartItems
            .Where(c => c.UserItemId == userId)
            .Select(l => new OrderLineItem
            {
                ProductItemId = l.ProductItemId,
                Title = l.ProductItem.Title,
                Price = l.ProductItem.Price,
                Quantity = l.Quantity,
                SelectedSize = l.SelectedSize,
                SelectedColor = l.SelectedColor,
                ImageUrl = l.ProductItem.ProductImages
                            .OrderBy(s => s.SortOrder)
                            .Select(u => u.URL)
                            .FirstOrDefault(),
            })
            .ToListAsync(ct);

            if (lines.Count == 0)
                return BadRequest("Корзина пуста");

            var digits = new string(dto.CreditCardNumber.Where(char.IsDigit).ToArray());
            var last4 = digits[^4..];
            var brand = DetectCardBrand.DetectBrand(digits);

            var paymentMethod = new PaymentMethod
            {
                Last4 = last4,
                Brand = brand
            };

            var orderItem = new OrderItem
            {
                UserItemId = userId,
                Region = dto.Region,
                City = dto.City,
                Street = dto.Street,
                StreetNumber = dto.StreetNumber,
                ApartmentNumber = dto.ApartmentNumber,
                Delivery = dto.Delivery,
                Lines = lines
            };

            var parts = dto.CardExpired.Split('/');
            int.TryParse(parts[0], out var mm);
            int.TryParse(parts[1], out var yy);
            var year = yy < 100 ? 2000 + yy : yy;
            if (new DateTime(year, mm, 1).AddMonths(1) <= DateTime.UtcNow)
                return BadRequest("Срок действия карты истек");

            if (lines.Any(l => l.Quantity <= 0))
                return BadRequest("Некорректное количество");

            var productIds = lines.Select(l => l.ProductItemId).Distinct().ToList();
            var products = await _context.ProductItems
                .Where(i => productIds.Contains(i.Id))
                .ToDictionaryAsync(p => p.Id, ct);

            foreach (var g in lines.GroupBy(p => p.ProductItemId))
            {
                if (!products.TryGetValue(g.Key, out var prod))
                    return BadRequest($"Продукт {g.Key} не найден");
                var qty = g.Sum(c => c.Quantity);
                if (qty <= 0)
                    return BadRequest("Некорректное количество");
                if (prod.StockQuantity < qty)
                    return BadRequest($"Недостаточно товара {g.Key} на складе");
            }

            using var tx = await _context.Database.BeginTransactionAsync(ct);
            try
            {
                foreach (var g in lines.GroupBy(p => p.ProductItemId))
                {
                    products.TryGetValue(g.Key, out var prod);
                    var qty = g.Sum(c => c.Quantity);
                    prod.StockQuantity -= qty;
                }

                orderItem.PaymentMethod = paymentMethod;

                await _context.OrderItems.AddAsync(orderItem, ct);
                await _context.SaveChangesAsync(ct);

                await _context.CartItems
                    .Where(i => i.UserItemId == userId)
                    .ExecuteDeleteAsync(ct);

                await tx.CommitAsync(ct);

                return Ok(new { Message = "Заказ успешно создан", OrderId = orderItem.Id });
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }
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
            var userTokenId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

            if (string.IsNullOrEmpty(userTokenId) || !long.TryParse(userTokenId, out var userId))
                return Unauthorized("Сессия недействительна");

            var order = await _context.OrderItems
                .Include(o => o.Lines)
                .Include(o => o.PaymentMethod)
                .FirstOrDefaultAsync(o => o.Id == orderId && o.UserItemId == userId, ct);

            if (order is null)
                return NotFound("Заказ не найден");

            if (OrderStatusResolver.Resolve(order.CreatedAt) != Enums.OrderStatus.InProgress)
                return BadRequest("Невозможно удалить заказ, который уже завершен");

            var ids = order.Lines.Select(l => l.ProductItemId).Distinct().ToList();
            var products = await _context.ProductItems
                .Where(p => ids.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id, ct);

            using var tx = await _context.Database.BeginTransactionAsync(ct);
            try
            {
                if (order.PaymentMethod is not null)
                    _context.PaymentMethods.Remove(order.PaymentMethod);
                _context.OrderLineItems.RemoveRange(order.Lines);
                _context.OrderItems.Remove(order);
                foreach (var g in order.Lines.GroupBy(l => l.ProductItemId))
                {
                    if (products.TryGetValue(g.Key, out var prod))
                        prod.StockQuantity += g.Sum(l => l.Quantity);
                }

                await _context.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }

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
            var userTokenId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

            if (string.IsNullOrEmpty(userTokenId) || !long.TryParse(userTokenId, out var userId))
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
            var userTokenId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

            if (string.IsNullOrEmpty(userTokenId) || !long.TryParse(userTokenId, out var userId))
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
