using abibas_back.Enums;
namespace abibas_back.DTOs
{
    /// <summary>
    /// Дто для получения заказа
    /// </summary>
    public class OrderItemDTO
    {
        public long Id { get; set; }
        public long UserItemId { get; set; }
        public OrderStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<OrderLineDTO> Lines { get; set; } = new();
        public PaymentMethodDTO? Payment { get; set; }
    }
}
