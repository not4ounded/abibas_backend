namespace abibas_back.DTOs
{
    /// <summary>
    /// Дто для изменения количества товара в корзине
    /// </summary>
    public class CartQuantityChangeDTO
    {
        public long CartItemId { get; set; }
        public int NewQuantity { get; set; }
    }
}
