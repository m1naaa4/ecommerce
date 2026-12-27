using FashionStore.Core;

namespace FashionStore.Business;

public abstract class OrderState
{
    public abstract OrderStatus Status { get; }
    protected abstract bool Allows(OrderStatus next);
    public void Transition(Order order, OrderStatus next)
    {
        if (order.Status != Status || !Allows(next))
            throw new InvalidOperationException($"Cannot move {order.Status} to {next}.");
        order.Status = next;
    }
    public static OrderState For(OrderStatus status) => status switch
    {
        OrderStatus.Created => new CreatedState(),
        OrderStatus.PendingPayment => new PendingPaymentState(),
        OrderStatus.Paid => new PaidState(),
        OrderStatus.Shipped => new ShippedState(),
        OrderStatus.Delivered => new DeliveredState(),
        OrderStatus.Cancelled => new CancelledState(),
        _ => throw new ArgumentOutOfRangeException(nameof(status))
    };
}
public sealed class CreatedState : OrderState
{
    public override OrderStatus Status => OrderStatus.Created;
    protected override bool Allows(OrderStatus next) => next is OrderStatus.PendingPayment or OrderStatus.Cancelled;
}
public sealed class PendingPaymentState : OrderState
{
    public override OrderStatus Status => OrderStatus.PendingPayment;
    protected override bool Allows(OrderStatus next) => next is OrderStatus.Paid or OrderStatus.Cancelled;
}
public sealed class PaidState : OrderState
{
    public override OrderStatus Status => OrderStatus.Paid;
    protected override bool Allows(OrderStatus next) => next is OrderStatus.Shipped or OrderStatus.Cancelled;
}
public sealed class ShippedState : OrderState
{
    public override OrderStatus Status => OrderStatus.Shipped;
    protected override bool Allows(OrderStatus next) => next == OrderStatus.Delivered;
}
public sealed class DeliveredState : OrderState
{
    public override OrderStatus Status => OrderStatus.Delivered;
    protected override bool Allows(OrderStatus next) => false;
}
public sealed class CancelledState : OrderState
{
    public override OrderStatus Status => OrderStatus.Cancelled;
    protected override bool Allows(OrderStatus next) => false;
}
