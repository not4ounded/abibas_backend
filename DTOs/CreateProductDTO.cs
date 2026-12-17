using abibas_back.Enums;
using System.ComponentModel.DataAnnotations;

namespace abibas_back.DTOs
{
    /// <summary>
    /// Дто для создания продукта (нужны админ права в JWT)
    /// </summary>
    public class CreateProductDTO
    {
        [Required] public string Title { get; set; } = string.Empty;
        [Required] public string Description { get; set; } = string.Empty;
        [Required] public string ShortDescription { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int StockQuantity { get; set; }
        public double AverageRating { get; set; }
        public bool IsFreeShipping { get; set; }
        public Category CurrentCategory { get; set; }
        public ColorItem Color { get; set; } 
        public List<Types> ProductTypes { get; set; }
        public List<Tag> ProductTags { get; set; } = new();
        public List<SizeItem> Sizes { get; set; } = new();
        public List<CreateProductImageDTO> Images { get; set; } = new();
        public List<CreateTechnicalDetailDTO> TechnicalDetails { get; set; } = new();
    }
}
