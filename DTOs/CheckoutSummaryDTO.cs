using abibas_back.Enums;
using System.ComponentModel.DataAnnotations;

namespace abibas_back.DTOs
{
    public class CheckoutSummaryDTO
    {
        public List<CartItemDTO> CartItems { get; set; } = new();
        public decimal CartTotalPrice { get; set; }
    }
}
