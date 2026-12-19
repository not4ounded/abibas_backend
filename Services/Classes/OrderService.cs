using abibas_back.DTOs;
using abibas_back.Enums;
using abibas_back.Models;
using abibas_back.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace abibas_back.Services.Classes
{
    /// <summary>
    /// Сервис бизнес логики заказа
    /// </summary>
    public class OrderService : IOrderService
    {
        private readonly AppDbContext _context;

        public OrderService(AppDbContext context) => _context = context;

        /// <summary>
        /// Создание заказа
        /// </summary>
        /// <param name="dto">ДТО чекаут процесса</param>
        /// <param name="ct">Cancellation token</param>
        /// <returns></returns>
        public async Task<Result<long>> CreateOrderAsync(long userId, CheckoutProcessDTO dto, CancellationToken ct = default)
        {
            if (!Enum.IsDefined(typeof(DeliveryType), dto.Delivery) || dto.Delivery == default)
                return Result<long>.Fail("Не выбран тип доставки");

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
                return Result<long>.Fail("Корзина пуста");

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

            // парсинг даты
            var parts = dto.CardExpired.Split('/');
            int.TryParse(parts[0], out var mm);
            int.TryParse(parts[1], out var yy);
            var year = yy < 100 ? 2000 + yy : yy;
            if (new DateTime(year, mm, 1).AddMonths(1) <= DateTime.UtcNow)
                return Result<long>.Fail("Срок действия карты истек");

            if (lines.Any(l => l.Quantity <= 0))
                return Result<long>.Fail("Некорректное количество");

            var productIds = lines.Select(l => l.ProductItemId).Distinct().ToList();
            var products = await _context.ProductItems
                .Where(i => productIds.Contains(i.Id))
                .ToDictionaryAsync(p => p.Id, ct);

            foreach (var g in lines.GroupBy(p => p.ProductItemId))
            {
                if (!products.TryGetValue(g.Key, out var prod))
                    return Result<long>.Fail($"Продукт {g.Key} не найден", 404);
                var qty = g.Sum(c => c.Quantity);
                if (qty <= 0)
                    return Result<long>.Fail("Некорректное количество");
                if (prod.StockQuantity < qty)
                    return Result<long>.Fail($"Недостаточно товара {g.Key} на складе");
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

                return Result<long>.Ok(orderItem.Id);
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
        /// <param name="userId">айди юзера</param>
        /// <param name="orderId">Айди заказа</param>
        /// <param name="ct">Cancellation token</param>
        /// <returns></returns>
        public async Task<Result<long>> RemoveOrderAsync(long userId, long orderId, CancellationToken ct = default)
        {
            var order = await _context.OrderItems
                .Include(o => o.Lines)
                .Include(o => o.PaymentMethod)
                .FirstOrDefaultAsync(o => o.Id == orderId && o.UserItemId == userId, ct);

            if (order is null)
                return Result<long>.Fail("Заказ не найден", 404);

            if (OrderStatusResolver.Resolve(order.CreatedAt) != Enums.OrderStatus.InProgress)
                return Result<long>.Fail("Невозможно удалить заказ, который уже завершен");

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
                return Result<long>.Ok(order.Id);
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }
        }
    }
}
