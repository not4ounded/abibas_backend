namespace abibas_back.DTOs
{
    /// <summary>
    /// Дто для обновления количества товаров в корзине
    /// </summary>
    public class UpdateCartItemDTO
    {
        public List<CartQuantityChangeDTO> QuantityChanges { get; set; } = new();
    }
}
