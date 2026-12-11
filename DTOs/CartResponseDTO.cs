namespace abibas_back.DTOs
{
    public class CartResponseDTO
    {
        public long UserItemId { get; set; }
        public List<CartItemDTO> CartItems { get; set; } = new();
    }
}
