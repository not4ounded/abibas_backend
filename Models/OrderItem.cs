using abibas_back.Enums;

namespace abibas_back.Models
{
    public class OrderItem
    {
        public long Id { get; set; }
        public long UserItemId { get; set; }
        public UserItem UserItem { get; set; } = null!;
        public OrderStatus Status { get; set; } = OrderStatus.InProgress;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public long? PaymentMethodId { get; set; }
        public PaymentMethod? PaymentMethod { get; set; } = null!;
        public List<OrderLineItem> Lines { get; set; } = new();
    }
}
