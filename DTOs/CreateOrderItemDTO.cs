namespace abibas_back.DTOs
{
    public class CreateOrderItemDTO
    {
        // 1. ProductItemId 2. StockQuantity
        public List<ValueTuple<int, int>> QuantityChanges = new();
    }
}
