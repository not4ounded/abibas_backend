using System.ComponentModel.DataAnnotations;

namespace abibas_back.Models
{
    public class PaymentMethod
    {
        [Key]
        public long Id {  get; set; }
        public long UserItemId { get; set; }
        public UserItem UserItem { get; set; } = null!;
        public OrderItem? OrderItem { get; set; }
        public string Last4 {  get; set; } = string.Empty;
        public string Brand { get; set; } = string.Empty;
    }
}
