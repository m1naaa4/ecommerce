using System.ComponentModel.DataAnnotations;
using FashionStore.Core;
using FashionStore.Business;

namespace FashionStore.Web.ViewModels;

public class CatalogModel
{
    public List<Product> Products { get; set; } = [];
    public List<Category> Categories { get; set; } = [];
    public string? Search { get; set; }
    public int? Category { get; set; }
    public string? Size { get; set; }
    public string? Color { get; set; }
    public string? Sort { get; set; }
    public bool Sale { get; set; }
    public int Page { get; set; }
    public int Pages { get; set; }
    public List<string> Sizes { get; set; } = [];
    public List<string> Colors { get; set; } = [];
}
public class HomeModel
{
    public List<Product> New { get; set; } = [];
    public List<Product> Best { get; set; } = [];
    public List<Category> Categories { get; set; } = [];
}
public class LoginModel
{
    public bool ChooseRole { get; set; }
    public string Mode { get; set; } = "client";
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, DataType(DataType.Password)] public string Password { get; set; } = "";
    public string? ReturnUrl { get; set; }
}
public class RegisterModel : LoginModel
{
    [Required, MaxLength(100)] public string FirstName { get; set; } = "";
    [Required, MaxLength(100)] public string LastName { get; set; } = "";
}
public class ProfileModel
{
    [Required, MaxLength(100)] public string FirstName { get; set; } = "";
    [Required, MaxLength(100)] public string LastName { get; set; } = "";
}
public class AddressModel
{
    public int Id { get; set; }
    [Required, MaxLength(150)] public string Line { get; set; } = "";
    [Required, MaxLength(80)] public string City { get; set; } = "";
    [Required, MaxLength(20)] public string PostalCode { get; set; } = "";
    [Required, MaxLength(80)] public string Country { get; set; } = "";
}
public record CheckoutModel(Cart Cart, PriceQuote Quote, List<Address> Addresses, string? Code);
public record DashboardModel(int Products, int Customers, int Orders, decimal Revenue, int Pending, int OutOfStock,
    List<Order> Recent, List<OrderItem> Best, List<decimal> Sales);
