using abibas_back.DTOs;
using abibas_back.Services.Classes;

namespace abibas_back.Services.Interfaces
{
    /// <summary>
    /// Контракт сервиса оформления заказа
    /// </summary>
    public interface IOrderService
    {
        Task<Result<long>> CreateOrderAsync(long userId, CheckoutProcessDTO dto, CancellationToken ct = default);
        Task<Result<long>> RemoveOrderAsync(long userId, long orderId, CancellationToken ct = default);
    }
}
