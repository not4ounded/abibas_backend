using abibas_back.Enums;
using Swashbuckle.AspNetCore.Annotations;
using System.ComponentModel.DataAnnotations;

namespace abibas_back.DTOs
{
    /// <summary>
    /// Дто для Query-параметров получения каталога
    /// </summary>
    public class UserQueryParamsDTO
    {
        [SwaggerSchema("Номер страницы (начиная с 1)")]
        [Range(1, int.MaxValue)] public int Page { get; set; }
        [SwaggerSchema("Количество элементов на странице. По умолчанию 18")]
        [Range(1, 20)] public int Size { get; set; } = 18;
        [SwaggerSchema("Поисковый запрос")]
        public string? Search {  get; set; }
        [SwaggerSchema("Текущая категория")]
        public Category CurrentCategory { get; set; }
        [SwaggerSchema("Текущий тип")]
        public Types CurrentType { get; set; }
        [SwaggerSchema("Текущий размер")]
        public SizeItem CurrentSize { get; set; } = 0;
        [SwaggerSchema("Минимальная цена. По умолчанию 0")]
        public int MinPrice { get; set; }
        [SwaggerSchema("Максимальная цена. По умолчанию int.MaxVal")]
        public int MaxPrice { get; set; } = int.MaxValue;
    }
}
