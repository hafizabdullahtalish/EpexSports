using ApexSports.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ApexSports.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductVariant> ProductVariants => Set<ProductVariant>();
    public DbSet<Address> Addresses => Set<Address>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Review> Reviews => Set<Review>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        b.Entity<Product>().HasOne(p => p.Category).WithMany(c => c.Products)
            .HasForeignKey(p => p.CategoryId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<ProductVariant>().HasOne(v => v.Product).WithMany(p => p.Variants)
            .HasForeignKey(v => v.ProductId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<CartItem>().HasIndex(c => new { c.UserId, c.VariantId }).IsUnique();
        b.Entity<Order>().HasIndex(o => o.OrderNumber).IsUnique();
        b.Entity<OrderItem>().HasOne(i => i.Order).WithMany(o => o.Items)
            .HasForeignKey(i => i.OrderId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<Review>().HasOne(r => r.Product).WithMany(p => p.Reviews)
            .HasForeignKey(r => r.ProductId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<Review>().HasIndex(r => new { r.ProductId, r.UserId }).IsUnique();

        // Fix: avoid multiple cascade paths (SQL Server error 1785)
        b.Entity<CartItem>().HasOne(c => c.Product).WithMany()
            .HasForeignKey(c => c.ProductId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<CartItem>().HasOne(c => c.Variant).WithMany()
            .HasForeignKey(c => c.VariantId).OnDelete(DeleteBehavior.Restrict);

        foreach (var e in b.Model.GetEntityTypes())
            foreach (var p in e.GetProperties().Where(p => p.ClrType == typeof(decimal) || p.ClrType == typeof(decimal?)))
                p.SetPrecision(18); // scale set below via column type
        foreach (var e in b.Model.GetEntityTypes())
            foreach (var p in e.GetProperties().Where(p => p.ClrType == typeof(decimal) || p.ClrType == typeof(decimal?)))
                p.SetColumnType("decimal(18,2)");
    }
}