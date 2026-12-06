using abibas_back.Enums;
using System.ComponentModel.DataAnnotations;

namespace abibas_back.Models
{
    public class ProductItem
    {
        public long Id { get; set;  }
        [Required] public string Description {  get; set; } = string.Empty;
        [Required] public string ShortDescription { get; set; } = string.Empty;
        [Required] public string Title { get; set; } = string.Empty;
        public decimal Price { get; set; }
        [Range(0, 5, ErrorMessage = "Рейтинг может быть от 0 до 5")] public double AverageRating { get; set; } = 0;
        public Category CurrentCategory { get; set; }
        public List<SizeItem> Sizes { get; set; } = new();
        public List<Types> ProductTypes { get; set; } = new();
        public List<ColorItem> Colors { get; set; } = new();
        public bool IsFreeShipping {  get; set; }
        public bool IsFreeShippingAndReturns {  get; set; }
        public List<ProductImage> ProductImages { get; set; } = new();  
        public List<TechnicalDetailItem> TechnicalDetails { get; set; } = new();
        public List<Tag> ProductTags { get; set; } = new();
    }
}
