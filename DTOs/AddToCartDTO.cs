using abibas_back.Enums;

namespace abibas_back.DTOs
{
    /// <summary>
    /// Дто добавления товара в корзину
    /// </summary>
    public class AddToCartDTO
    {
        public long ProductItemId { get; set; }
        public int Quantity { get; set; }
        public SizeItem Size { get; set; }
        public ColorItem Color { get; set; }
    }
}
