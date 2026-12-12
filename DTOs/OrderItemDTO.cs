using abibas_back.Enums;

namespace abibas_back.DTOs
{
    public class OrderItemDTO
    {
        public long Id { get; set; }
        public long UserItemId { get; set; }
        public OrderStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<CartItemDTO> CartItems { get; set; } = new();
    }
}
