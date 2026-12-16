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
        public async Task<IActionResult> CreateOrderAsync([FromBody] CheckoutProcessDTO dto)
        {
            var userTokenId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

            if (string.IsNullOrEmpty(userTokenId) || !long.TryParse(userTokenId, out var userId))
                return Unauthorized("Сессия недействительна");

            if (Enum.IsDefined(typeof(DeliveryType), dto.Delivery) || dto.Delivery == default)
                return BadRequest("Не выбран тип доставки");

            var lines = await _context.CartItems
            .Where(c => c.UserItemId == userId)
            .Include(p => p.ProductItem)
            .Select(l => new OrderLineItem
            {
                ProductItemId = l.ProductItemId,
                Title = l.ProductItem.Title,
                Price = l.ProductItem.Price,
                Quantity = l.Quantity < l.ProductItem.StockQuantity ? l.Quantity : l.ProductItem.StockQuantity,
                SelectedSize = l.SelectedSize,
                SelectedColor = l.SelectedColor,
                ImageUrl = l.ProductItem.ProductImages
                            .Where(i => i.SortOrder == 1)
                            .Select(u => u.URL)
                            .FirstOrDefault()
            })
            .ToListAsync();

            if (lines is null || lines.Count == 0)
                return BadRequest("Корзина пуста");

            string last4 = dto.CreditCardNumber[^4..];

            var paymentMethod = new PaymentMethod
            {
                UserItemId = userId,
                Last4 = last4,
                Brand = DetectCardBrand.DetectBrand(dto.CreditCardNumber)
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

            using var tx = await _context.Database.BeginTransactionAsync();
            try
            {
                await _context.PaymentMethods.AddAsync(paymentMethod);
                orderItem.PaymentMethodId = paymentMethod.Id;

                await _context.OrderItems.AddAsync(orderItem);
                await _context.SaveChangesAsync();

                await _context.ProductItems.Where(p => lines.Select(l => l.ProductItemId).Contains(p.Id))
                    .ForEachAsync(p =>
                    {
                        var qty = lines.Where(q => q.ProductItemId == p.Id).Sum(l => l.Quantity);
                        if (qty != null)
                        {
                            p.StockQuantity -= qty;
                        }
                    });
                await _context.CartItems
                    .Where(i => i.ProductItemId == userId)
                    .ExecuteDeleteAsync();

                await tx.CommitAsync();

                return Ok(new { Message = "Заказ успешно создан", OrderId = orderItem.Id });
            }
            catch
            {
                await tx.RollbackAsync();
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
                .FirstOrDefaultAsync(o => o.Id == orderId && o.UserItemId == userId);

            if (order is null)
                return NotFound("Заказ не найден");

            if (OrderStatusResolver.Resolve(order.CreatedAt) != Enums.OrderStatus.InProgress)
                return BadRequest("Невозможно удалить заказ, который уже завершен");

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
                    Status = OrderStatusResolver.Resolve(s.CreatedAt),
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
                    }).ToList()
                }).ToListAsync(ct);

            if (orders.Count == 0)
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
                    Status = OrderStatusResolver.Resolve(i.CreatedAt),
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

            if (allOrders is null || allOrders.Count == 0)
                return Ok(new {});

            return Ok(allOrders);
        }
    }
}
