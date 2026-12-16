using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;
using DomainErrors = BlaBlaDinner.Domain.Common.Errors.Errors;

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

    public static ErrorOr<Money> Create(int amount, string currency)
    {
        if (amount < 0)
        {
            return DomainErrors.Common.Invalid("Common.MoneyAmount", "Money amount cannot be negative.");
        }

        if (string.IsNullOrWhiteSpace(currency) || currency.Trim().Length != 3 ||
            !currency.Trim().All(char.IsAsciiLetter))
        {
            return DomainErrors.Common.Invalid("Common.MoneyCurrency", "Currency must be an ISO-4217 alpha-3 code.");
        }

        return new Money(amount, currency.Trim().ToUpperInvariant());
    }

    public static ErrorOr<Money> Zero(string currency) => Create(0, currency);

    public ErrorOr<Money> Add(Money other)
    {
        var currencyResult = EnsureSameCurrency(other);
        if (currencyResult.IsError)
        {
            return currencyResult.Errors;
        }

        return Create(Amount + other.Amount, Currency);
    }

    public ErrorOr<Money> Multiply(int factor) => Create(Amount * factor, Currency);

    private ErrorOr<Success> EnsureSameCurrency(Money other)
    {
        if (!string.Equals(Currency, other.Currency, StringComparison.Ordinal))
        {
            return DomainErrors.Common.Conflict("Common.MoneyCurrencyMismatch", "Cannot mix currencies.");
        }

        return Result.Success;
    }

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Amount;
        yield return Currency;
    }

    public override string ToString() => $"{Currency} {Amount}";
}
