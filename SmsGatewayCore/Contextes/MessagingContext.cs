using Microsoft.EntityFrameworkCore;
using SmsGatewayCore.Models;

namespace SmsGatewayCore.Contextes;

public class MessagingContext : DbContext
{
    public DbSet<Customer> Customers { get; set; }
    public DbSet<Message> Messages { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder options)
        => options.UseSqlServer(
            "Server=.;Database=MessagingSystem;Trusted_Connection=True;",
            sqlOptions => sqlOptions.EnableRetryOnFailure()); // پشتیبانی از تلاش مجدد در خطاهای انتقالی

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // ایندکس‌های حیاتی برای عملکرد بالا
        builder.Entity<Customer>()
            .HasIndex(c => c.Id)
            .IsUnique();

        builder.Entity<Message>()
            .HasIndex(m => m.CustomerId)
            .IncludeProperties(m => m.SentAt); // بهینه‌سازی گزارش‌گیری

        builder.Entity<Message>()
            .HasIndex(m => m.SentAt);
    }
}
