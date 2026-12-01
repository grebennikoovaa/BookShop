
namespace BookShop.Orders.Domain.ValueObjects;

public sealed record Money
{
    public decimal Amount { get; }
    public string Currency { get; }

    public Money(decimal amount, string currency)
    {
        if (amount <= 0)
            throw new ArgumentOutOfRangeException(nameof(amount));

        if (string.IsNullOrWhiteSpace(currency) ||
            currency.Length != 3 ||
            currency.Any(character => !char.IsLetter(character)))
        {
            throw new ArgumentException(
                "Currency must contain exactly three letters.",
                nameof(currency));
        }

        Amount = amount;
        Currency = currency.ToUpperInvariant();
    }
}
