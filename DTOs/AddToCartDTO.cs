using abibas_back.Enums;
using abibas_back.Models;

namespace abibas_back.DTOs
{
    public class AddToCartDTO
    {
        public long ProductItemId { get; set; }
        public int Quantity { get; set; }
        public SizeItem Size { get; set; }
        public ColorItem Color { get; set; }
    }
}
