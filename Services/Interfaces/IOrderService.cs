using abibas_back.DTOs;
using abibas_back.Services.Classes;
using Microsoft.AspNetCore.Mvc;

namespace abibas_back.Services.Interfaces
{
    public interface IOrderService
    {
        Task<Result<long>> CreateOrderAsync(long userId, CheckoutProcessDTO dto, CancellationToken ct = default);
        Task<Result<long>> RemoveOrderAsync(long userId, long orderId, CancellationToken ct = default);
    }
}
