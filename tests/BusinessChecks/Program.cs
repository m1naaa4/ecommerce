using FashionStore.Business;
using FashionStore.Core;
using FashionStore.Data;
using Microsoft.EntityFrameworkCore;

static void Check(bool condition, string message)
{
    if (!condition) throw new Exception(message);
}
var pricing = new PricingService();
var promotions = new List<Promotion> {
    new() { Kind = PromotionKind.Code, Code = "SAVE", IsFixed = true, Amount = 5, Active = true, Starts = DateTime.UtcNow.AddDays(-1), Ends = DateTime.UtcNow.AddDays(1) },
    new() { Kind = PromotionKind.Category, CategoryId = 1, Amount = 10, Active = true, Starts = DateTime.UtcNow.AddDays(-1), Ends = DateTime.UtcNow.AddDays(1) },
    new() { Kind = PromotionKind.Percentage, Amount = 50, Active = true, Starts = DateTime.UtcNow.AddDays(-2), Ends = DateTime.UtcNow.AddDays(-1) }
};
var quote = pricing.Quote([(100m, 2, 1), (20m, 1, 2)], promotions, "SAVE", 5.90m);
Check(quote.Initial == 220 && quote.Discount == 20 && quote.Final == 205.90m, "Discount selection and delivery");
Check(pricing.Quote([(10m, 1, 2), (20m, 1, 3)], promotions, "SAVE", 0).Discount == 5, "Fixed code applies once");
Check(pricing.Quote([(10m, 1, 3)], [], null, 0).Final == 10, "Normal price");
var order = new Order();
OrderState.For(order.Status).Transition(order, OrderStatus.PendingPayment);
OrderState.For(order.Status).Transition(order, OrderStatus.Paid);
OrderState.For(order.Status).Transition(order, OrderStatus.Shipped);
try { OrderState.For(order.Status).Transition(order, OrderStatus.Cancelled); throw new Exception("Invalid transition accepted"); }
catch (InvalidOperationException) { }
OrderState.For(order.Status).Transition(order, OrderStatus.Delivered);
try { OrderState.For(order.Status).Transition(order, OrderStatus.Paid); throw new Exception("Terminal state accepted"); }
catch (InvalidOperationException) { }
Console.WriteLine("Pricing and order state checks passed.");
using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
    .UseSqlServer(@"Server=(localdb)\MSSQLLocalDB;Database=FashionStore;Trusted_Connection=True;TrustServerCertificate=True").Options);
Check(!db.Database.HasPendingModelChanges(), "The EF model differs from the migration snapshot.");
Console.WriteLine("Migration snapshot matches the SQL Server model.");

