using Microsoft.EntityFrameworkCore;

namespace abibas_back.Models
{
    /// <summary>
    /// Класс связи между БД и классами C# (моделями)
    /// </summary>
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        // Список сущностей бд
        public DbSet<UserItem> UserItems { get; set; }
        public DbSet<RefreshTokenItem> RefreshTokenItems { get; set; }
        public DbSet<PasswordResetTokenItem> PasswordResetTokenItems { get; set; }
        public DbSet<PendingRegistrationItem> PendingRegistrationsItems { get; set; }
        public DbSet<ProductItem> ProductItems { get; set; }
        public DbSet<ProductImage> ProductImages { get; set; }
        public DbSet<TechnicalDetailItem> TechnicalDetailItems { get; set; }
        public DbSet<CartItem> CartItems { get; set; }
        public DbSet<PaymentMethod> PaymentMethods { get; set; }
        public DbSet<VerificationCodeItem> VerificationCodeItems { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }
        public DbSet<OrderLineItem> OrderLineItems { get; set; }
    }
}
