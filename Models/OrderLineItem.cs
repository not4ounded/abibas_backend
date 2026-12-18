using abibas_back.Enums;

namespace abibas_back.Models
{
    /// <summary>
    /// Снимок заказа
    /// </summary>
    public class OrderLineItem
    {
        public long Id { get; set; }
        public long OrderItemId { get; set; }
        public OrderItem OrderItem { get; set; } = null!;
        public long ProductItemId {  get; set; }
        public ProductItem? ProductItem { get; set; }

        public string Title { get; set; } = null!;
        public decimal Price { get; set; }
        public int Quantity { get; set; }
        public SizeItem SelectedSize { get; set; }
        public ColorItem SelectedColor { get; set; }

        public string? ImageUrl { get; set; }
    }
}
