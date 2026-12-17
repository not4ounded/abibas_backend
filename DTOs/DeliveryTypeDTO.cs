using System.ComponentModel.DataAnnotations;

namespace abibas_back.DTOs
{
    /// <summary>
    /// Дто для доставки 
    /// </summary>
    public class DeliveryTypeDTO
    {
        [Required] public string DeliveryType { get; set; }
        [Required] public decimal Price { get; set; }
    }
}
