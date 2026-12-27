using System.ComponentModel.DataAnnotations;
using FashionStore.Core;

namespace FashionStore.Web.ViewModels;
public class ProductEdit
{
    public int Id { get; set; }
    [Required, MaxLength(140)] public string Name { get; set; } = "";
    [Required, MaxLength(2000)] public string Description { get; set; } = "";
    [Range(0.01, 100000)] public decimal Price { get; set; }
    [Range(1, int.MaxValue)] public int CategoryId { get; set; }
    public bool Active { get; set; } = true;
    public bool BestSeller { get; set; }
    public IFormFile? Image { get; set; }
}
public class VariantEdit
{
    public int Id { get; set; }
    public string? Version { get; set; }
    [Range(1, int.MaxValue)] public int ProductId { get; set; }
    [Required, MaxLength(20)] public string Size { get; set; } = "";
    [Required, MaxLength(40)] public string Color { get; set; } = "";
    [Required, MaxLength(60)] public string Sku { get; set; } = "";
    [Range(0, 1000000)] public int Stock { get; set; }
    [Range(0.01, 100000)] public decimal? Price { get; set; }
}
public class CategoryEdit
{
    public int Id { get; set; }
    [Required, MaxLength(80)] public string Name { get; set; } = "";
    public bool Active { get; set; } = true;
}
public class PromotionEdit
{
    public int Id { get; set; }
    [Required, MaxLength(80)] public string Name { get; set; } = "";
    [MaxLength(40)] public string? Code { get; set; }
    public PromotionKind Kind { get; set; }
    [Range(0.01, 100000)] public decimal Amount { get; set; }
    public bool IsFixed { get; set; }
    public int? CategoryId { get; set; }
    public DateTime Starts { get; set; } = DateTime.UtcNow.Date;
    public DateTime Ends { get; set; } = DateTime.UtcNow.Date.AddDays(30);
    public bool Active { get; set; } = true;
}
