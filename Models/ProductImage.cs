namespace abibas_back.Models
{
    /// <summary>
    /// Изображение продукта
    /// </summary>
    public class ProductImage
    {
        public long Id { get; set; }

        public string URL { get; set; } = null!;
        public int SortOrder { get; set; } = 1;
        public string Caption { get; set; } = null!;

        public long ProductItemId {  get; set; }
        public ProductItem ProductItem { get; set; } = null!;
    }
}
