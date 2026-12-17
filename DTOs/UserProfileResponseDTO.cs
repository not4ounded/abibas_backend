using System.ComponentModel.DataAnnotations;

namespace abibas_back.DTOs
{
    /// <summary>
    /// Дто для получения профиля пользователя
    /// </summary>
    public class UserProfileResponseDTO
    {
        [Required] public string FirstName { get; set; }
        [Required] public string LastName { get; set; }
        [Required, EmailAddress] public string Email { get; set; }
        [Required] public string PhoneNum { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
