using abibas_back.Enums;
using System.ComponentModel.DataAnnotations;

namespace abibas_back.DTOs
{
    public class CheckoutProcessDTO
    {
        [Required] public string Region { get; set; } = string.Empty;
        [Required] public string City { get; set; } = string.Empty;
        [Required] public string Street { get; set; } = string.Empty;
        [Required] public string StreetNumber { get; set; } = string.Empty;
        [Required] public string ApartmentNumber { get; set; } = string.Empty;
        public DeliveryType Delivery { get; set; }
        [CreditCard(ErrorMessage = "Введите корректный номер карты")]
        [Required] public string CreditCardNumber { get; set; } = string.Empty;
        [RegularExpression(@"^((1[0-2])|([0-9]))\/\d{2}$")]
        [Required] public string CardExpired { get; set; } = string.Empty;
        [Length(3, 3, ErrorMessage = "Введите корректный CVV")]
        [Required] public string CVV { get; set; } = string.Empty;
        public string? PromoCode { get; set; }
    }
}
