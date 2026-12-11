namespace abibas_back.DTOs
{
    public class CreateOrderItemDTO
    {
        public List<ValueTuple<int, int>> QuantityChanges = new();
    }
}
