using abibas_back.Enums;
using System.ComponentModel.DataAnnotations;

namespace abibas_back.Models
{
    /// <summary>
    /// пендинг таблица пользователей
    /// </summary>
    public class PendingRegistrationItem
    {
        public long Id { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        [EmailAddress(ErrorMessage = "Введите корректный Email адрес")]
        public string Email { get; set; }
        public string PhoneNum { get; set; }
        public string PasswordHash { get; set; }
        public bool AgreeToTerms { get; set;}
        public RoleStatus Role { get; set; } = RoleStatus.UserRole;
    }
}
