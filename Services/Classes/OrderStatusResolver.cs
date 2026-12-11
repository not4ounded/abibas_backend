using abibas_back.Enums;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace abibas_back.Services.Classes
{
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
