using abibas_back.DTOs;
using abibas_back.Enums;
using abibas_back.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace abibas_back.Controllers
{
    [ApiController]
    [Route("checkout")]
    public class CheckoutController : ControllerBase
    {
        private readonly AppDbContext _context;

        public CheckoutController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        [Route("summary")]
        [Authorize]
        public async Task<ActionResult<CheckoutSummaryDTO>> GetCheckoutAsync()
        {
            var userTokenId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

            if (string.IsNullOrEmpty(userTokenId) || !long.TryParse(userTokenId, out var userId))
                return Unauthorized("Сессия недействительна");

            var cartItems = await _context.CartItems
                .AsNoTracking()
                .Where(c => c.UserItemId == userId)
                .Select(m => new CartItemDTO
                {
                    UserItemId = m.UserItemId,
                    ProductItemId = m.ProductItemId,
                    CartItemId = m.Id,
                    Title = m.ProductItem.Title,
                    Price = m.ProductItem.Price,
                    Quantity = m.Quantity,
                    StockQuantity = m.ProductItem.StockQuantity,
                    IsFreeShipping = m.ProductItem.IsFreeShipping,
                    SelectedSize = m.SelectedSize,
                    SelectedColor = m.SelectedColor,
                    ImageUrl = m.ProductItem.ProductImages
                                .Where(i => i.SortOrder == 1)
                                .Select(u => u.URL)
                                .FirstOrDefault(),
                    InStock = m.ProductItem.StockQuantity > 0 ? true : false
                })
                .ToListAsync();

            if (cartItems.Count == 0)
                return BadRequest("Корзина пуста");

            decimal cartTotalPrice = 0;
            foreach (var cartItem in cartItems)
            {
                cartTotalPrice += cartItem.Price * cartItem.Quantity;
            }

            List<DeliveryTypeDTO> deliveryTypes = new()
            {
                new DeliveryTypeDTO { DeliveryType = nameof(DeliveryType.Standard), Price = 0 },
                new DeliveryTypeDTO { DeliveryType = nameof(DeliveryType.Quick), Price = 1500 }
            };

            var checkoutSummary = new CheckoutSummaryDTO
            {
                CartItems = cartItems,
                CartTotalPrice = cartTotalPrice,
                DeliveryTypes = deliveryTypes
            };

            return Ok(new { Message = "Итоги оформления заказа получены", Summary = checkoutSummary });
        }
    }
}
