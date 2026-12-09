namespace abibas_back.DTOs
{
    public class OrderItemDTO
    {
        public List<CartItemDTO> CartItems { get; set; } = new();
    }
}
