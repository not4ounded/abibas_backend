using abibas_back.Enums;
using System.ComponentModel.DataAnnotations;

namespace abibas_back.DTOs
{
    /// <summary>
    /// Дто для вещей внутри заказа
    /// </summary>
    public class OrderLineDTO
    {
        public long ProductItemId { get; set; }
        [Required] public string Title { get; set; } = null!;
        public decimal Price { get; set; }
        public int Quantity { get; set; }
        public SizeItem SelectedSize { get; set; }
        public ColorItem SelectedColor { get; set; }
        public string? ImageUrl { get; set; }
    }
}
