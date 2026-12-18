using abibas_back.Enums;

namespace abibas_back.Services.Classes
{
    /// <summary>
    /// Резолвер статуса заказа (длительность 5 минут)
    /// </summary>
    public static class OrderStatusResolver
    {
        public static OrderStatus Resolve(DateTime createdAtUTC)
        {
            var age = DateTime.UtcNow - createdAtUTC;
            return age.TotalMinutes switch
            {
                < 5 => OrderStatus.InProgress,
                _ => OrderStatus.Delivered
            };
        }
    }
}
