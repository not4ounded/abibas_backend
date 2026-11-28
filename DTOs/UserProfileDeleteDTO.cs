using System.ComponentModel.DataAnnotations;

namespace abibas_back.DTOs
{
    public class UserProfileDeleteDTO
    {
        [Required] public string Password { get; set; }
    }
}
