using System.ComponentModel.DataAnnotations;

namespace abibas_back.DTOs
{
    /// <summary>
    /// Дто для повторной отправки 6-ти знач. кода и сброса пароля
    /// </summary>
    public class UserResetDTO
    {
        [Required(ErrorMessage = "Введите Email")]
        [EmailAddress(ErrorMessage = "Введите корректный Email адрес")]
        public string Email {  get; set; }
    }
}
