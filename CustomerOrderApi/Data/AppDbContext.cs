using CustomerOrderApi.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CustomerOrderApi.Data
{
    /// <summary>
    /// Контекст базы данных EF Core (SQL Server: ProductDb) с поддержкой ASP.NET Identity,
    /// существующих таблиц Customers, Orders, Products, а также таблиц ChatMessages и SecurityAuditLogs.
    /// </summary>
    public class AppDbContext : IdentityDbContext<IdentityUser>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options) { }

        public DbSet<Customer> Customers => Set<Customer>();
        public DbSet<Order> Orders => Set<Order>();
        public DbSet<Product> Products => Set<Product>();
        public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();
        public DbSet<SecurityAuditLog> SecurityAuditLogs => Set<SecurityAuditLog>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Связь один ко многим: Customer -> Orders
            modelBuilder.Entity<Order>()
                .HasOne<Customer>()
                .WithMany()
                .HasForeignKey(o => o.CustomerId);

            // Настройка таблицы истории сообщений чата
            modelBuilder.Entity<ChatMessage>(b =>
            {
                b.HasKey(m => m.Id);
                b.Property(m => m.Text).HasMaxLength(4000);
                b.HasIndex(m => new { m.GroupName, m.SentAt });
                b.HasIndex(m => new { m.ToUserId, m.SentAt });
                b.HasIndex(m => new { m.FromUserId, m.SentAt });
            });

            // Настройка таблицы аудита подозрительных запросов
            modelBuilder.Entity<SecurityAuditLog>(b =>
            {
                b.HasKey(l => l.Id);
                b.HasIndex(l => l.CreatedAt);
            });

            // Начальные данные (Seeding) для чистых миграций
            modelBuilder.Entity<Customer>().HasData(
                new Customer { Id = 1, Name = "Иван Иванов", Email = "ivan@example.com" },
                new Customer { Id = 2, Name = "Мария Петрова", Email = "maria@example.com" }
            );

            modelBuilder.Entity<Order>().HasData(
                new Order { Id = 1, CustomerId = 1, Product = "Ноутбук", Amount = 50000m, CreatedAt = new DateTime(2025, 10, 10) },
                new Order { Id = 2, CustomerId = 2, Product = "Смартфон", Amount = 30000m, CreatedAt = new DateTime(2025, 12, 10) }
            );

            modelBuilder.Entity<Product>().HasData(
                new Product { Id = 1, Name = "Laptop", Price = 1500m, Category = "Electronics" },
                new Product { Id = 2, Name = "Mouse", Price = 25m, Category = "Accessories" },
                new Product { Id = 3, Name = "Keyboard", Price = 45m, Category = "Accessories" },
                new Product { Id = 4, Name = "Monitor", Price = 300m, Category = "Electronics" }
            );
        }
    }
}
