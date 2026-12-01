namespace BookShop.Orders.Domain.ValueObjects;

public readonly record struct PaymentId
{
    public Guid Value { get; }

    public PaymentId(Guid value)
    {
        if (value == Guid.Empty)
            throw new ArgumentException(
                "PaymentId cannot be empty.",
                nameof(value));

        Value = value;
    }

    public static PaymentId New() => new(Guid.NewGuid());
}