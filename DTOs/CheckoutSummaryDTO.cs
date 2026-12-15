using abibas_back.Enums;
using System.ComponentModel.DataAnnotations;

namespace abibas_back.DTOs
{
    public class CheckoutSummaryDTO
    {
        public List<CartItemDTO> CartItems { get; set; } = new();
        [Required] public string Region { get; set; }
        [Required] public string City { get; set; }
        [Required] public string Street { get; set; }
        [Required] public string StreetNumber { get; set; }
        [RegularExpression("^[0-9]{4}$")]
        [Required] public string ApartmentNumber { get; set; }
        public DeliveryType Delivery { get; set; }
        [CreditCard(ErrorMessage = "Введите корректный номер карты")]
        [Required] public string CreditCardNumber { get; set; }
        [RegularExpression(@"^((1[0-2])|([0-9]))\/\d{2}$")]
        [Required] public string CardExpired { get; set; }
        [Length(3, 3, ErrorMessage = "Введите корректный CVV")]
        [Required] public string CVV { get; set; }
        public decimal TotalPrice { get; set; }
        public string? PromoCode { get; set; }
    }
}
