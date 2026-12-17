using abibas_back.Enums;
using abibas_back.Models;

namespace abibas_back.DTOs
{
    /// <summary>
    /// Дто для элемента корзины
    /// </summary>
    public class CartItemDTO
    {
        public long UserItemId { get; set; }
        public long CartItemId { get; set; }
        public long ProductItemId {  get; set; }
        public string Title { get; set; } = null!;
        public decimal Price { get; set; }
        public int Quantity { get; set; }
        public int StockQuantity { get; set; }
        public bool IsFreeShipping { get; set; }
        public SizeItem SelectedSize { get; set; }
        public ColorItem SelectedColor { get; set; }
        public string? ImageUrl { get; set; }
        public bool InStock { get; set; }
        public ProductItem ProductItem { get; set; } = null!;
    }
}