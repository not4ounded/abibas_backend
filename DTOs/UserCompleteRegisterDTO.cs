using System.ComponentModel.DataAnnotations;

namespace abibas_back.DTOs
{
    /// <summary>
    /// Дто для подтверждения регистрации
    /// </summary>
    public class UserCompleteRegisterDTO
    {
        [Required, EmailAddress(ErrorMessage = "Неккоректный формат Email")]
        public string Email { get; set; }
        [Required, Length(6, 6)] public string VerificationCode { get; set; }
    }
}
