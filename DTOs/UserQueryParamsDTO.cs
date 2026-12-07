using abibas_back.Enums;
using abibas_back.Models;
using System.ComponentModel.DataAnnotations;

namespace abibas_back.DTOs
{
    public class UserQueryParamsDTO
    {
        [Range(1, int.MaxValue)] public int Page {  get; set; }
        [Range(1, 20)] public int Size { get; set; } = 18;
        public string? Search {  get; set; }
        public Category CurrentCategory { get; set; }
        public Types CurrentType { get; set; }
        public SizeItem CurrentSize { get; set; }
        public int MinPrice { get; set; }
        public int MaxPrice { get; set; }
    }
}
