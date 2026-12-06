using abibas_back.Enums;
using System.ComponentModel.DataAnnotations;

namespace abibas_back.DTOs
{
    public class UserQueryParamsDTO
    {
        [Range(1, int.MaxValue)] public int Page {  get; set; }
        [Range(1, 20)] public int Size { get; set; } = 18;
        public string? Search {  get; set; }
        public Category CurrentCategory { get; set; }
        public List<Types>? ProductTypes { get; set; }
        public List<SizeItem>? Sizes { get; set; }
        public ValueTuple PriceRange { get; set; }
    }
}
