using abibas_back.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace abibas_back.Services.Interfaces
{
    public interface IOrderService
    {
        Task<IActionResult> CreateOrderAsync([FromBody] CheckoutProcessDTO dto, CancellationToken ct = default);
        Task<IActionResult> RemoveOrderAsync([FromRoute] long orderId, CancellationToken ct = default);
    }
}
