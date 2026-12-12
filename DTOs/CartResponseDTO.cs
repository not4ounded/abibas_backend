namespace abibas_back.DTOs
{
    public class CartResponseDTO
    {
        public List<CartItemDTO> CartItems { get; set; } = new();
    }
}
