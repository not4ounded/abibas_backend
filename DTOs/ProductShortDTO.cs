using abibas_back.Enums;

namespace abibas_back.DTOs
{
    /// <summary>
    /// DTO for product card
    /// </summary>
    public class ProductShortDTO
    {
        public long Id { get; set; }
        public string Title { get; set; } = null!;
        public string ShortDescription { get; set; } = null!;
        public decimal Price { get; set; }
        public string? ImageURL { get; set; }
        public List<ColorItem> ColorItems { get; set; } = new();
        public List<Tag> Tags { get; set; } = new();
    }
}
