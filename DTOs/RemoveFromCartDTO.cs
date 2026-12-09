using abibas_back.Enums;

namespace abibas_back.DTOs
{
    public class RemoveFromCartDTO
    {
        public long CartItemId { get; set; }
        public SizeItem SelectedSize { get; set; }
        public ColorItem SelectedColor { get; set; }
    }
}
