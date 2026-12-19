using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace ApexSports.Models;

public class ApplicationUser : IdentityUser
{
    [MaxLength(100)] public string FullName { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public enum OrderStatus { Pending, Confirmed, Processing, Shipped, Delivered, Cancelled }
public enum SkillLevel { Beginner, Intermediate, Pro }

public class Category
{
    public int Id { get; set; }
    [Required, MaxLength(80)] public string Name { get; set; } = "";
    [MaxLength(300)] public string Description { get; set; } = "";
    [MaxLength(300)] public string ImagePath { get; set; } = "";
    public List<Product> Products { get; set; } = new();
}

public class Product
{
    public int Id { get; set; }
    [Required, MaxLength(140)] public string Name { get; set; } = "";
    [Required, MaxLength(80)] public string Brand { get; set; } = "";
    [Required, MaxLength(60)] public string Sport { get; set; } = "";
    public SkillLevel SkillLevel { get; set; } = SkillLevel.Beginner;
    [Required, MaxLength(1200)] public string Description { get; set; } = "";
    [Range(1, 10000000)] public decimal Price { get; set; }
    public decimal? CompareAtPrice { get; set; }
    [MaxLength(300)] public string ImagePath { get; set; } = "/images/products/placeholder.svg";
    public bool IsActive { get; set; } = true;
    public bool IsFeatured { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public int CategoryId { get; set; }
    public Category? Category { get; set; }
    public List<ProductVariant> Variants { get; set; } = new();
    public List<Review> Reviews { get; set; } = new();
    public int TotalStock => Variants.Sum(v => v.Stock);
    public double AverageRating => Reviews.Where(r => r.IsApproved).Select(r => (double?)r.Rating).Average() ?? 0;
}

public class ProductVariant
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    [Required, MaxLength(60)] public string SizeLabel { get; set; } = "Standard";
    [MaxLength(60)] public string Colour { get; set; } = "";
    [Range(0, 100000)] public int Stock { get; set; }
    public decimal PriceAdjustment { get; set; }
    public string Label => string.IsNullOrWhiteSpace(Colour) ? SizeLabel : $"{SizeLabel} / {Colour}";
}

public class Address
{
    public int Id { get; set; }
    public string UserId { get; set; } = "";
    [Required, MaxLength(100)] public string FullName { get; set; } = "";
    [Required, MaxLength(30)] public string Phone { get; set; } = "";
    [Required, MaxLength(250)] public string Line1 { get; set; } = "";
    [Required, MaxLength(80)] public string City { get; set; } = "";
    [MaxLength(20)] public string PostalCode { get; set; } = "";
    public bool IsDefault { get; set; }
}

public class CartItem
{
    public int Id { get; set; }
    public string UserId { get; set; } = "";
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public int VariantId { get; set; }
    public ProductVariant? Variant { get; set; }
    [Range(1, 99)] public int Quantity { get; set; } = 1;
}

public class Order
{
    public int Id { get; set; }
    [MaxLength(30)] public string OrderNumber { get; set; } = "";
    public string UserId { get; set; } = "";
    public ApplicationUser? User { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public decimal Subtotal { get; set; }
    public decimal DeliveryFee { get; set; }
    public decimal Total { get; set; }
    [MaxLength(40)] public string PaymentMethod { get; set; } = "Cash on Delivery";
    [MaxLength(40)] public string PaymentStatus { get; set; } = "Pending";
    [MaxLength(100)] public string ShipFullName { get; set; } = "";
    [MaxLength(30)] public string ShipPhone { get; set; } = "";
    [MaxLength(250)] public string ShipLine1 { get; set; } = "";
    [MaxLength(80)] public string ShipCity { get; set; } = "";
    [MaxLength(20)] public string ShipPostalCode { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<OrderItem> Items { get; set; } = new();
}

public class OrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public Order? Order { get; set; }
    public int? ProductId { get; set; }
    public int? VariantId { get; set; }
    [MaxLength(160)] public string ProductName { get; set; } = "";
    [MaxLength(100)] public string VariantLabel { get; set; } = "";
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public decimal LineTotal => UnitPrice * Quantity;
}

public class Review
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public string UserId { get; set; } = "";
    public ApplicationUser? User { get; set; }
    [Range(1, 5)] public int Rating { get; set; }
    [MaxLength(120)] public string Title { get; set; } = "";
    [MaxLength(1000)] public string Comment { get; set; } = "";
    public bool IsApproved { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
