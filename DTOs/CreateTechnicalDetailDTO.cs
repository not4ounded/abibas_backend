using System.ComponentModel.DataAnnotations;

namespace abibas_back.DTOs
{
    /// <summary>
    /// Дто для создания технич. деталей
    /// </summary>
    public class CreateTechnicalDetailDTO
    {
        [Required] public string Name { get; set; }
        [Required] public string Value { get; set; }
        [Range(1, int.MaxValue, ErrorMessage = "Номер для сортировки должен быть положительным числом")]
        [Required] public int SortOrder { get; set; }
    }
}
