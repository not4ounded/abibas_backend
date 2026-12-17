namespace abibas_back.DTOs
{
    /// <summary>
    /// Дто для метода оплаты
    /// </summary>
    public class PaymentMethodDTO
    {
        public string Last4 { get; set; } = string.Empty;
        public string Brand { get; set; } = string.Empty;
    }
}
