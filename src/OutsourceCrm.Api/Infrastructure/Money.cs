namespace OutsourceCrm.Api.Infrastructure;

/// <summary>Rules every stored amount follows: money columns are <c>numeric(18,2)</c> (SPEC §2).</summary>
public static class Money
{
    private const decimal Ceiling = 10_000_000_000_000_000m;

    /// <summary>Refuses an amount that is not positive, has more than two decimals, or does not fit the column.</summary>
    public static decimal Positive(decimal amount, string field) =>
        amount > 0 ? Fits(amount, field) : throw new FieldValidationException(field, ["The amount must be more than zero."]);

    /// <summary>As <see cref="Positive"/>, but zero is allowed: for an amount that may not be known yet.</summary>
    public static decimal NonNegative(decimal amount, string field) =>
        amount >= 0 ? Fits(amount, field) : throw new FieldValidationException(field, ["The amount cannot be negative."]);

    private static decimal Fits(decimal amount, string field)
    {

        if (decimal.Round(amount, 2) != amount)
        {
            throw new FieldValidationException(field, ["Use at most two decimal places."]);
        }

        return amount < Ceiling ? amount : throw new FieldValidationException(field, ["The amount is too large."]);
    }
}
