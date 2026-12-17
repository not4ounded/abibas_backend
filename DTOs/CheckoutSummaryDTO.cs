namespace abibas_back.DTOs
{
    /// <summary>
    /// Дто для загрузки корзины, итоговой стоимости (без учета доставки) 
    /// и типа доставки (со стоимостью)
    /// </summary>
    public class CheckoutSummaryDTO
    {
        public List<CartItemDTO> CartItems { get; set; } = new();
        public decimal CartTotalPrice { get; set; }
        public List<DeliveryTypeDTO> DeliveryTypes { get; set; } = new();
    }
}
