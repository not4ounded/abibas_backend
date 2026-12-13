using abibas_back.Enums;
using System.ComponentModel.DataAnnotations.Schema;

namespace abibas_back.Models
{
    /// <summary>
    /// Cart item
    /// </summary>
    public class CartItem
    {
        public long Id { get; set; }
        public int Quantity {  get; set; }
        public SizeItem SelectedSize {  get; set; }
        public ColorItem SelectedColor {  get; set; }
        [ForeignKey("UserItem")]
        public long UserItemId { get; set; }
        public UserItem? UserItem { get; set; }
        [ForeignKey("ProductItem")]
        public long ProductItemId { get; set; }
        public ProductItem? ProductItem { get; set; } 
    }
}
