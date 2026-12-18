using abibas_back.Enums;

namespace abibas_back.Models
{
    /// <summary>
    /// Заказ
    /// </summary>
    public class OrderItem
    {
        public long Id { get; set; }
        public long UserItemId { get; set; }
        public UserItem UserItem { get; set; } = null!;
        public OrderStatus Status { get; set; } = OrderStatus.InProgress;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public long? PaymentMethodId { get; set; }
        public PaymentMethod? PaymentMethod { get; set; } = null!;

        public string Region { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public string Street { get; set; } = string.Empty;
        public string StreetNumber { get; set; } = string.Empty;
        public string ApartmentNumber { get; set; } = string.Empty;
        public DeliveryType Delivery { get; set; }

        public List<OrderLineItem> Lines { get; set; } = new();
    }
}
