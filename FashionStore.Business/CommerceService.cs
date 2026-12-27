using System.Data;
using FashionStore.Core;
using FashionStore.Data;
using Microsoft.EntityFrameworkCore;

namespace FashionStore.Business;

public sealed class CommerceService(ApplicationDbContext db, PricingService pricing)
{
    public async Task ApplyDisplayPrices(IEnumerable<Product> products)
    {
        var promotions = await db.Promotions.AsNoTracking().Where(p => p.Active).ToListAsync();
        foreach (var p in products)
        {
            var quote = pricing.Quote([(p.Price, 1, p.CategoryId)], promotions, null, 0);
            p.DisplayPrice = quote.Discount > 0 ? quote.Final : null;
            foreach (var v in p.Variants)
            {
                var variantQuote = pricing.Quote([(v.Price ?? p.Price, 1, p.CategoryId)], promotions, null, 0);
                v.DisplayPrice = variantQuote.Final;
            }
        }
    }
    public static decimal UnitPrice(ProductVariant v) => v.Price ?? v.Product.Price;
    public Task<Cart?> Cart(string user) => db.Carts.Include(c => c.Items).ThenInclude(i => i.Variant)
        .ThenInclude(v => v.Product).ThenInclude(p => p.Images).SingleOrDefaultAsync(c => c.UserId == user);
    public async Task Add(string user, int variantId, int quantity)
    {
        if (quantity < 1 || quantity > 99) throw new InvalidOperationException("Invalid quantity.");
        var v = await db.ProductVariants.Include(v => v.Product).SingleOrDefaultAsync(v => v.Id == variantId);
        if (v is null || !v.Product.Active || v.Stock < quantity) throw new InvalidOperationException("Variant unavailable.");
        var cart = await Cart(user);
        if (cart is null) { cart = new Cart { UserId = user }; db.Carts.Add(cart); }
        var item = cart.Items.SingleOrDefault(i => i.VariantId == variantId);
        if ((item?.Quantity ?? 0) + quantity > Math.Min(v.Stock, 99)) throw new InvalidOperationException("Insufficient stock.");
        if (item is null) cart.Items.Add(new CartItem { VariantId = variantId, Quantity = quantity });
        else item.Quantity += quantity;
        await db.SaveChangesAsync();
    }
    public async Task Update(string user, int itemId, int quantity)
    {
        var cart = await Cart(user);
        var item = cart?.Items.SingleOrDefault(i => i.Id == itemId) ?? throw new InvalidOperationException("Item not found.");
        if (quantity == 0) db.CartItems.Remove(item);
        else
        {
            if (quantity < 1 || quantity > 99 || !item.Variant.Product.Active || quantity > item.Variant.Stock)
                throw new InvalidOperationException("Insufficient stock.");
            item.Quantity = quantity;
        }
        await db.SaveChangesAsync();
    }
    public async Task<PriceQuote> Quote(Cart cart, string? code)
    {
        var promotions = await db.Promotions.AsNoTracking().Where(p => p.Active).ToListAsync();
        return pricing.Quote(cart.Items.Select(i => (UnitPrice(i.Variant), i.Quantity, i.Variant.Product.CategoryId)),
            promotions, code, cart.Items.Count == 0 ? 0 : 5.90m);
    }
    public async Task<int> Checkout(string user, int addressId, string? code, bool success)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var address = await db.Addresses.SingleOrDefaultAsync(a => a.Id == addressId && a.UserId == user)
            ?? throw new InvalidOperationException("Select a valid address.");
        var cart = await Cart(user);
        if (cart is null || cart.Items.Count == 0) throw new InvalidOperationException("Your bag is empty.");
        foreach (var i in cart.Items)
            if (!i.Variant.Product.Active || i.Quantity > i.Variant.Stock || i.Quantity < 1)
                throw new InvalidOperationException("An item is no longer available.");
        var quote = await Quote(cart, code);
        var order = new Order { UserId = user, ShippingAddress = $"{address.Line}, {address.PostalCode} {address.City}, {address.Country}",
            Subtotal = quote.Initial, Discount = quote.Discount, Delivery = quote.Delivery, Total = quote.Final };
        OrderState.For(order.Status).Transition(order, OrderStatus.PendingPayment);
        foreach (var i in cart.Items)
            order.Items.Add(new OrderItem { VariantId = i.VariantId, Name = i.Variant.Product.Name,
                Size = i.Variant.Size, Color = i.Variant.Color, Quantity = i.Quantity, UnitPrice = UnitPrice(i.Variant) });
        order.Payments.Add(new Payment { Amount = quote.Final, Success = success });
        if (success)
        {
            foreach (var i in cart.Items)
            {
                int changed = await db.ProductVariants.Where(v => v.Id == i.VariantId && v.Stock >= i.Quantity)
                    .ExecuteUpdateAsync(s => s.SetProperty(v => v.Stock, v => v.Stock - i.Quantity));
                if (changed != 1) throw new InvalidOperationException("Stock changed. Please review your bag.");
                db.StockMovements.Add(new StockMovement { VariantId = i.VariantId, Delta = -i.Quantity, Reason = "Order paid" });
            }
            OrderState.For(order.Status).Transition(order, OrderStatus.Paid);
            db.CartItems.RemoveRange(cart.Items);
        }
        db.Orders.Add(order);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return order.Id;
    }
    public async Task ChangeStatus(int id, OrderStatus next, string? owner = null)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var order = await db.Orders.Include(o => o.Items).SingleOrDefaultAsync(o => o.Id == id && (owner == null || o.UserId == owner))
            ?? throw new InvalidOperationException("Order not found.");
        if (owner != null && next != OrderStatus.Cancelled) throw new InvalidOperationException("Forbidden.");
        var previous = order.Status;
        if (next == OrderStatus.Paid) throw new InvalidOperationException("Payment must be processed at checkout.");
        OrderState.For(previous).Transition(order, next);
        if (previous == OrderStatus.Paid && next == OrderStatus.Cancelled)
            foreach (var i in order.Items)
            {
                await db.ProductVariants.Where(v => v.Id == i.VariantId)
                    .ExecuteUpdateAsync(s => s.SetProperty(v => v.Stock, v => v.Stock + i.Quantity));
                db.StockMovements.Add(new StockMovement { VariantId = i.VariantId, Delta = i.Quantity, Reason = "Order cancelled" });
            }
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }
}
