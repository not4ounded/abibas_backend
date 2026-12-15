namespace abibas_back.DTOs
{
    public class UpdateCartItemDTO
    {
        public List<CartQuantityChangeDTO> QuantityChanges { get; set; } = new();
    }
}
