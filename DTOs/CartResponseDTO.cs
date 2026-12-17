namespace abibas_back.DTOs
{
    /// <summary>
    /// Дто для ответа на запрос корзины пользователя
    /// </summary>
    public class CartResponseDTO
    {
        public List<CartItemDTO> CartItems { get; set; } = new();
    }
}
