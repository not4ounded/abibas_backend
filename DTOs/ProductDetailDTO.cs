using abibas_back.Enums;
using System.ComponentModel.DataAnnotations;

namespace abibas_back.DTOs
{
    /// <summary>
    /// DTO for product card 
    /// </summary>
    public class ProductDetailDTO
    {
        public long Id { get; set; }
        [Required] public string Title { get; set; } = string.Empty;
        [Required] public string Description { get; set; } = string.Empty;
        [Required] public string ShortDescription { get; set; } = string.Empty;
        public int Quantity { get; set; } = 1;
        public decimal Price { get; set; }
        public double AverageRating { get; set; }
        public bool IsFreeShipping { get; set; }
        public bool IsFreeShippingAndReturns { get; set; }
        public Category CurrentCategory { get; set; }
        public List<ColorItem> Colors { get; set; } = new();
        public List<Types> ProductTypes { get; set; }
        public List<Tag> ProductTags { get; set; } = new();
        public List<SizeItem> Sizes { get; set; } = new();
        public List<ProductImageDTO> Images {  get; set; } = new();
        public List<TechnicalDetailDTO> TechnicalDetails { get; set;} = new();
    }
}
