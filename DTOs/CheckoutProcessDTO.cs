using abibas_back.Enums;
using System.ComponentModel.DataAnnotations;

namespace abibas_back.DTOs
{
    /// <summary>
    /// Дто для чекаута перед оформлением заказа (контактные данные, карты, тип доставки)
    /// </summary>
    public class CheckoutProcessDTO
    {
        [Required, StringLength(50)] public string Region { get; set; } = string.Empty;
        [Required, StringLength(100)] public string City { get; set; } = string.Empty;
        [Required, StringLength(100)] public string Street { get; set; } = string.Empty;
        [RegularExpression(@"^\d{1,5}[A-Za-zА-Яа-я]?([\/\-]\d{1,5}[A-Za-zА-Яа-я]?)?$", ErrorMessage = "Номер дома: 1–5 цифр, опционально буква")]
        [Required, StringLength(10)] public string StreetNumber { get; set; } = string.Empty;
        [RegularExpression(@"^\d{1,5}[A-Za-zА-Яа-я]?([\/\-]\d{1,5}[A-Za-zА-Яа-я]?)?$", ErrorMessage = "Номер дома: 1–5 цифр, опционально буква")]
        [StringLength(10)] public string? ApartmentNumber { get; set; } = string.Empty;
        [EnumDataType(typeof(DeliveryType), ErrorMessage = "Некорректный тип доставки")]
        public DeliveryType Delivery { get; set; } = DeliveryType.Standard;
        [CreditCard(ErrorMessage = "Введите корректный номер карты")]
        [Required] public string CreditCardNumber { get; set; } = string.Empty;
        [RegularExpression(@"^(0[1-9]|1[0-2])\/\d{2}(\d{2})?$", ErrorMessage = "Формат MM/YY")]
        [Required] public string CardExpired { get; set; } = string.Empty;
        [Required, RegularExpression(@"^\d{3,4}$", ErrorMessage = "Введите корректный CVV (3-4 цифры)")]
        public string CVV { get; set; } = string.Empty;
    }
}
