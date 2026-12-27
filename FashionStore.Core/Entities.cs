using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace FashionStore.Core;

public class ApplicationUser : IdentityUser
{
    [MaxLength(100)] public string FirstName { get; set; } = "";
    [MaxLength(100)] public string LastName { get; set; } = "";
    public List<Address> Addresses { get; set; } = [];
}
public class Address
{
    public int Id { get; set; }
    public string UserId { get; set; } = "";
    public ApplicationUser User { get; set; } = null!;
    [Required, MaxLength(150)] public string Line { get; set; } = "";
    [Required, MaxLength(80)] public string City { get; set; } = "";
    [Required, MaxLength(20)] public string PostalCode { get; set; } = "";
    [Required, MaxLength(80)] public string Country { get; set; } = "";
}
public class Category
{
    public int Id { get; set; }
    [Required, MaxLength(80)] public string Name { get; set; } = "";
    public bool Active { get; set; } = true;
}
public class Product
{
    public int Id { get; set; }
    [Required, MaxLength(140)] public string Name { get; set; } = "";
    [Required, MaxLength(2000)] public string Description { get; set; } = "";
    public decimal Price { get; set; }
    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;
    public bool Active { get; set; } = true;
    public bool BestSeller { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    [System.ComponentModel.DataAnnotations.Schema.NotMapped] public decimal? DisplayPrice { get; set; }
    public List<ProductImage> Images { get; set; } = [];
    public List<ProductVariant> Variants { get; set; } = [];
}
public class ProductImage
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    [Required, MaxLength(1000)] public string Url { get; set; } = "";
}
public class ProductVariant
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    [Required, MaxLength(20)] public string Size { get; set; } = "";
    [Required, MaxLength(40)] public string Color { get; set; } = "";
    [Required, MaxLength(60)] public string Sku { get; set; } = "";
    public int Stock { get; set; }
    public decimal? Price { get; set; }
    [System.ComponentModel.DataAnnotations.Schema.NotMapped] public decimal? DisplayPrice { get; set; }
    [Timestamp] public byte[] Version { get; set; } = [];
}
public class Cart
{
    public int Id { get; set; }
    public string UserId { get; set; } = "";
    public ApplicationUser User { get; set; } = null!;
    public List<CartItem> Items { get; set; } = [];
}
public class CartItem
{
    public int Id { get; set; }
    public int CartId { get; set; }
    public int VariantId { get; set; }
    public ProductVariant Variant { get; set; } = null!;
    public int Quantity { get; set; }
}
public enum OrderStatus { Created, PendingPayment, Paid, Shipped, Delivered, Cancelled }
public class Order
{
    public int Id { get; set; }
    public string UserId { get; set; } = "";
    public ApplicationUser User { get; set; } = null!;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public OrderStatus Status { get; set; }
    public decimal Subtotal { get; set; }
    public decimal Discount { get; set; }
    public decimal Delivery { get; set; }
    public decimal Total { get; set; }
    [MaxLength(400)] public string ShippingAddress { get; set; } = "";
    public List<OrderItem> Items { get; set; } = [];
    public List<Payment> Payments { get; set; } = [];
    [Timestamp] public byte[] Version { get; set; } = [];
}
public class OrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int VariantId { get; set; }
    public ProductVariant Variant { get; set; } = null!;
    [MaxLength(140)] public string Name { get; set; } = "";
    [MaxLength(20)] public string Size { get; set; } = "";
    [MaxLength(40)] public string Color { get; set; } = "";
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}
public class Payment
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public decimal Amount { get; set; }
    public bool Success { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
public enum PromotionKind { Code, Percentage, Category }
public class Promotion
{
    public int Id { get; set; }
    [Required, MaxLength(80)] public string Name { get; set; } = "";
    [MaxLength(40)] public string? Code { get; set; }
    public PromotionKind Kind { get; set; }
    public decimal Amount { get; set; }
    public bool IsFixed { get; set; }
    public int? CategoryId { get; set; }
    public DateTime Starts { get; set; }
    public DateTime Ends { get; set; }
    public bool Active { get; set; }
}
public class StockMovement
{
    public int Id { get; set; }
    public int VariantId { get; set; }
    public ProductVariant Variant { get; set; } = null!;
    public int Delta { get; set; }
    [MaxLength(100)] public string Reason { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
public class NewsletterSubscriber
{
    public int Id { get; set; }
    [Required, EmailAddress, MaxLength(254)] public string Email { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
