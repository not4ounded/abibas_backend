using abibas_back.Enums;
using System.ComponentModel.DataAnnotations;

namespace abibas_back.DTOs
{
    public class DeliveryTypeDTO
    {
        [Required] public string DeliveryType { get; set; }
        [Required] public decimal Price { get; set; }
    }
}
