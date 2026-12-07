using System.ComponentModel.DataAnnotations;

namespace abibas_back.DTOs
{
    /// <summary>
    /// DTO for Image
    /// </summary>
    public class ProductImageDTO
    {
        [Required] public long ProductId { get; set; }
        [Required] public string URL { get; set; } = string.Empty;
        [Required] public string Caption { get; set; } = string.Empty;
        [Range(1, int.MaxValue, ErrorMessage = "Номер для сортировки должен быть положительным числом")]
        [Required] public int SortOrder { get; set; }
    }
}
