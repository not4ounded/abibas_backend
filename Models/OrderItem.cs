namespace abibas_back.Models
{
    public class OrderItem
    {
        public long Id { get; set; }
        public long UserItemId { get; set; }
        public UserItem UserItem { get; set; } = null!;
        public List<CartItem> CartItems { get; set; } = new();
    }
}
