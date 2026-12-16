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
            .Include(p => p.ProductItem)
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
                            .FirstOrDefault()
            })
            .ToListAsync(ct);

            if (lines is null || lines.Count == 0)
                return BadRequest("Корзина пуста");

            var badLines = lines.Where(c => c.Quantity <= 0 || c.Quantity > c.ProductItem.StockQuantity).ToList();

            if (badLines.Count > 0)
                return BadRequest("Недостаточно товаров на складе");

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
            var mm = int.Parse(parts[0]);
            var yy = int.Parse(parts[1]);
            var year = yy < 100 ? 2000 + yy : yy;
            if (new DateTime(year, mm, 1).AddMonths(1) <= DateTime.UtcNow)
                return BadRequest("Срок действия карты истек");

            using var tx = await _context.Database.BeginTransactionAsync(ct);
            try
            {
                orderItem.PaymentMethod = paymentMethod;

                await _context.OrderItems.AddAsync(orderItem, ct);
                await _context.SaveChangesAsync(ct);

                var productIds = lines.Select(l => l.ProductItemId).Distinct().ToList();
                var products = await _context.ProductItems
                    .Where(i => productIds.Contains(i.Id))
                    .ToDictionaryAsync(p => p.Id, ct);

                foreach (var g in lines.GroupBy(p => p.ProductItemId))
                {
                    if (!products.TryGetValue(g.Key, out var prod))
                        return BadRequest($"Продукт {g.Key} не найден");
                    var qty = g.Sum(c => c.Quantity);
                    if (prod.StockQuantity < qty)
                        return BadRequest($"Недостаточно товара {g.Key} на складе");
                    prod.StockQuantity -= qty;
                }

                await _context.SaveChangesAsync(ct);

                await _context.CartItems
                    .Where(i => i.UserItemId == userId)
                    .ExecuteDeleteAsync(ct);

                await tx.CommitAsync(ct);

                return Ok(new { Message = "Заказ успешно создан", OrderId = orderItem.Id });
            }
            catch
            {
                await tx.RollbackAsync(ct);
                throw;
            }
        }

        [HttpDelete]
        [Route("remove_order/{orderId:long}")]
        [Authorize]
        [SwaggerOperation(Description = "Удаление заказа")]
        public async Task<IActionResult> RemoveOrderAsync([FromRoute] long orderId, CancellationToken ct)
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

            if (order.PaymentMethod is not null)
                _context.PaymentMethods.Remove(order.PaymentMethod);

            _context.OrderLineItems.RemoveRange(order.Lines);
            _context.OrderItems.Remove(order);

            await _context.SaveChangesAsync(ct);

            return Ok(new { Message = "Заказ успешно удален", OrderId = orderId });
        }

        [HttpGet]
        [Route("get_active_orders")]
        [Authorize]
        [SwaggerOperation(Description = "Получение активных заказов")]
        public async Task<ActionResult<OrderItemDTO>> GetActiveOrdersAsync(CancellationToken ct)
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
                    Payment = new PaymentMethodDTO
                    {
                        Brand = s.PaymentMethod.Brand,
                        Last4 = s.PaymentMethod.Last4
                    }
                }).ToListAsync(ct);

            if (orders.Count == 0)
                return NotFound("У пользователя нет заказов");

            foreach (var o in orders)
                o.Status = OrderStatusResolver.Resolve(o.CreatedAt);

            var activeOrders = orders.Where(o => o.Status == OrderStatus.InProgress).ToList();

            if (activeOrders is null || activeOrders.Count == 0)
                return NotFound("У пользователя нет активных заказов");

            return Ok(activeOrders);
        }

        [HttpGet]
        [Route("get_all_orders")]
        [Authorize]
        [SwaggerOperation(Description = "Получение всех заказов")]
        public async Task<ActionResult<OrderItemDTO>> GetAllOrdersAsync(CancellationToken ct)
        {
            var userTokenId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

            if (string.IsNullOrEmpty(userTokenId) || !long.TryParse(userTokenId, out var userId))
                return Unauthorized("Сессия недействительна");

            var allOrders = await _context.OrderItems
                .OrderByDescending(o => o.CreatedAt)
                .AsNoTracking()
                .Where(u => u.UserItemId == userId)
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
                    }).ToList()
                }).ToListAsync(ct);

            foreach (var o in allOrders)
                o.Status = OrderStatusResolver.Resolve(o.CreatedAt);

            if (allOrders is null || allOrders.Count == 0)
                return Ok(new {});

            return Ok(allOrders);
        }
    }
}
