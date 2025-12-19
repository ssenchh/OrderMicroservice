using Microsoft.EntityFrameworkCore;
using OrderMicroservice.Data.Seeders;
using OrderMicroservice.Domain.Entities;

namespace OrderMicroservice.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }
    
    public DbSet<Order> Orders { get; set; }
    public DbSet<OrderItem> OrderItems { get; set; }
    public DbSet<InventoryItem> InventoryItems { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        
        modelBuilder.Entity<InventoryItem>()
            .HasIndex(x => x.Sku)
            .IsUnique();

        modelBuilder.Entity<Order>()
            .HasIndex(o => new { o.CustomerId, o.IdempotencyKey })
            .IsUnique();

        modelBuilder.Entity<Order>()
            .Property(o => o.IdempotencyKey)
            .HasMaxLength(128);
        
        modelBuilder.Entity<Order>()
            .HasMany(o => o.Items)
            .WithOne(i => i.Order)
            .HasForeignKey(i => i.OrderId);

        modelBuilder.Entity<InventoryItem>().HasData(InventorySeeder.Data());
    }
}