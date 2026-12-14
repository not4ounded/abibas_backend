namespace abibas_back.DTOs
{
    public class UpdateCartItemDTO
    {
        public List<ValueTuple<int, int>> QuantityChanges { get; set; } = new();
    }
}
