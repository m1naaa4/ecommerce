using FashionStore.Core;

namespace FashionStore.Business;

public interface IPricingStrategy
{
    decimal Discount(decimal price, Promotion? promotion);
}
public sealed class NormalPriceStrategy : IPricingStrategy
{
    public decimal Discount(decimal price, Promotion? promotion) => 0;
}
public sealed class PromoCodeStrategy : IPricingStrategy
{
    public decimal Discount(decimal price, Promotion? p) => p is null ? 0 :
        Math.Clamp(p.IsFixed ? p.Amount : price * p.Amount / 100, 0, price);
}
public sealed class PercentageDiscountStrategy : IPricingStrategy
{
    public decimal Discount(decimal price, Promotion? p) => Math.Clamp(price * (p?.Amount ?? 0) / 100, 0, price);
}
public sealed class CategoryDiscountStrategy : IPricingStrategy
{
    public decimal Discount(decimal price, Promotion? p) => Math.Clamp(price * (p?.Amount ?? 0) / 100, 0, price);
}
public record PriceQuote(decimal Initial, decimal Discount, decimal Delivery)
{
    public decimal Final => Initial - Discount + Delivery;
}
public sealed class PricingService
{
    public PriceQuote Quote(IEnumerable<(decimal Price, int Quantity, int Category)> lines,
        IEnumerable<Promotion> promotions, string? code, decimal delivery)
    {
        decimal initial = 0, discount = 0;
        var active = promotions.Where(p => p.Active && p.Starts <= DateTime.UtcNow && p.Ends > DateTime.UtcNow).ToList();
        foreach (var line in lines)
        {
            var price = line.Price * line.Quantity;
            initial += price;
            decimal best = new NormalPriceStrategy().Discount(price, null);
            foreach (var p in active)
            {
                IPricingStrategy? strategy = p.Kind switch
                {
                    PromotionKind.Percentage => new PercentageDiscountStrategy(),
                    PromotionKind.Category when p.CategoryId == line.Category => new CategoryDiscountStrategy(),
                    _ => null
                };
                if (strategy != null) best = Math.Max(best, strategy.Discount(price, p));
            }
            discount += Math.Round(best, 2, MidpointRounding.AwayFromZero);
        }
        if (!string.IsNullOrWhiteSpace(code))
        {
            var codeStrategy = new PromoCodeStrategy();
            var codeDiscount = active.Where(p => p.Kind == PromotionKind.Code &&
                string.Equals(code.Trim(), p.Code, StringComparison.OrdinalIgnoreCase))
                .Select(p => codeStrategy.Discount(initial, p)).DefaultIfEmpty(0).Max();
            discount = Math.Max(discount, Math.Round(codeDiscount, 2, MidpointRounding.AwayFromZero));
        }
        return new(initial, discount, delivery);
    }
}
