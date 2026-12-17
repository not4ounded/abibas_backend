using abibas_back.DTOs;
using abibas_back.Models;
using abibas_back.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace abibas_back.Services.Classes
{
    public class OrderService : IOrderService
    {
        private readonly AppDbContext _context;

        public OrderService(AppDbContext context) => _context = context;

        public async Task<IActionResult> CreateOrderAsync([FromBody] CheckoutProcessDTO dto, CancellationToken ct = default)
        {
            
        }

        public async Task<IActionResult> RemoveOrderAsync([FromRoute] long orderId, CancellationToken ct = default)
        {

        }
    }
}
