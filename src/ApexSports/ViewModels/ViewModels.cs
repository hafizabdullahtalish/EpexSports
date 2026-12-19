using System.ComponentModel.DataAnnotations;
using ApexSports.Models;

namespace ApexSports.ViewModels;

public class RegisterVm
{
    [Required, MaxLength(100)] public string FullName { get; set; } = "";
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, DataType(DataType.Password)] public string Password { get; set; } = "";
    [DataType(DataType.Password), Compare(nameof(Password), ErrorMessage = "Passwords do not match.")] public string ConfirmPassword { get; set; } = "";
}
public class LoginVm
{
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, DataType(DataType.Password)] public string Password { get; set; } = "";
    public bool RememberMe { get; set; }
    public string? ReturnUrl { get; set; }
}
public class ProfileVm
{
    [Required, MaxLength(100)] public string FullName { get; set; } = "";
    [Phone] public string? PhoneNumber { get; set; }
    public string Email { get; set; } = "";
}
public class ChangePasswordVm
{
    [Required, DataType(DataType.Password)] public string CurrentPassword { get; set; } = "";
    [Required, DataType(DataType.Password)] public string NewPassword { get; set; } = "";
    [DataType(DataType.Password), Compare(nameof(NewPassword))] public string ConfirmPassword { get; set; } = "";
}
public class AddressVm
{
    public int Id { get; set; }
    [Required, MaxLength(100)] public string FullName { get; set; } = "";
    [Required, MaxLength(30)] public string Phone { get; set; } = "";
    [Required, MaxLength(250)] public string Line1 { get; set; } = "";
    [Required, MaxLength(80)] public string City { get; set; } = "";
    [MaxLength(20)] public string PostalCode { get; set; } = "";
    public bool IsDefault { get; set; }
}
public class ShopVm
{
    public List<Product> Products { get; set; } = new();
    public List<Category> Categories { get; set; } = new();
    public List<string> Sports { get; set; } = new();
    public string? Search { get; set; }
    public int? CategoryId { get; set; }
    public string? Sport { get; set; }
    public SkillLevel? Skill { get; set; }
    public string Sort { get; set; } = "featured";
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
    public int TotalCount { get; set; }
}
public class CheckoutVm
{
    public List<CartItem> Items { get; set; } = new();
    public List<Address> Addresses { get; set; } = new();
    public int? AddressId { get; set; }
    public AddressVm NewAddress { get; set; } = new();
    public bool UseNewAddress { get; set; }
    public decimal Subtotal { get; set; }
    public decimal DeliveryFee { get; set; }
    public decimal Total => Subtotal + DeliveryFee;
}
public class ProductFormVm
{
    public int Id { get; set; }
    [Required, MaxLength(140)] public string Name { get; set; } = "";
    [Required, MaxLength(80)] public string Brand { get; set; } = "";
    [Required, MaxLength(60)] public string Sport { get; set; } = "";
    public SkillLevel SkillLevel { get; set; }
    [Required, MaxLength(1200)] public string Description { get; set; } = "";
    [Range(1, 10000000)] public decimal Price { get; set; }
    public decimal? CompareAtPrice { get; set; }
    public string ImagePath { get; set; } = "";
    public IFormFile? ImageUpload { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsFeatured { get; set; }
    public int CategoryId { get; set; }
    public string VariantsText { get; set; } = "";
    public List<Category> Categories { get; set; } = new();
}
public class CategoryFormVm
{
    public int Id { get; set; }
    [Required, MaxLength(80)] public string Name { get; set; } = "";
    [MaxLength(300)] public string Description { get; set; } = "";
    [MaxLength(300)] public string ImagePath { get; set; } = "";
}
