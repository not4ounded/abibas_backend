namespace abibas_back.DTOs
{
    public class CheckoutSummaryDTO
    {
        public List<CartItemDTO> CartItems { get; set; } = new();
        public decimal CartTotalPrice { get; set; }
        public List<DeliveryTypeDTO> DeliveryTypes { get; set; } = new();
    }
}
