namespace abibas_back.DTOs
{
    /// <summary>
    /// Catalog DTO
    /// </summary>
    public class CatalogResponseDTO
    {
        // items list
        public List<ProductShortDTO> Items { get; set; } = new();
    }
}
