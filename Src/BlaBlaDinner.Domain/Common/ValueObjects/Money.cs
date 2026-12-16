using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.Common.ValueObjects;

/// <summary>
/// Shared kernel: non-negative amount in minor units with an ISO-4217 currency code.
/// Same-currency arithmetic only (Shared Kernel §2).
/// </summary>
public sealed class Money : ValueObject
{
    public int Amount { get; }
    public string Currency { get; }

    private Money(int amount, string currency)
    {
        Amount = amount;
        Currency = currency;
    }

    public static Money Create(int amount, string currency)
    {
        if (amount < 0)
        {
            throw new ArgumentException("Money amount cannot be negative.", nameof(amount));
        }

        if (string.IsNullOrWhiteSpace(currency) || currency.Trim().Length != 3 ||
            !currency.Trim().All(char.IsAsciiLetter))
        {
            throw new ArgumentException("Currency must be an ISO-4217 alpha-3 code.", nameof(currency));
        }

        return new Money(amount, currency.Trim().ToUpperInvariant());
    }

    public static Money Zero(string currency) => Create(0, currency);

    public Money Add(Money other)
    {
        EnsureSameCurrency(other);
        return Create(Amount + other.Amount, Currency);
    }

    public Money Multiply(int factor) => Create(Amount * factor, Currency);

    private void EnsureSameCurrency(Money other)
    {
        if (!string.Equals(Currency, other.Currency, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("MONEY_CURRENCY_MISMATCH: cannot mix currencies.");
        }
    }

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Amount;
        yield return Currency;
    }

    public override string ToString() => $"{Currency} {Amount}";
}
