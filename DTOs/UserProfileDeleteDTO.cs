using System.ComponentModel.DataAnnotations;

namespace abibas_back.DTOs
{
    /// <summary>
    /// Дто для удаления профиля пользователя
    /// </summary>
    public class UserProfileDeleteDTO
    {
        [Required] public string Password { get; set; }
    }
}
