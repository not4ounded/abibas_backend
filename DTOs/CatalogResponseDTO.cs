namespace abibas_back.DTOs
{
    /// <summary>
    /// Дто для ответа на запрос каталога 
    /// </summary>
    public class CatalogResponseDTO
    {
        public List<ProductShortDTO> Items { get; set; } = new();
    }
}
