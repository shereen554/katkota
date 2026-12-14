using Ecommerce.Application.Common;

namespace Ecommerce.Application.SheinRequests;

/// <summary>How the deposit for a SHEIN request is decided (Notion section 15). The business rule is still open.</summary>
public enum SheinDepositMode
{
    /// <summary>The Admin enters the deposit amount with each quote.</summary>
    Manual,
    /// <summary>The system calculates a fixed percentage of the final price.</summary>
    Percentage
}

/// <summary>Fixed deposit configuration, read once at startup from the <c>SheinRequests:Deposit</c> section.</summary>
public sealed record SheinDepositSettings
{
    private SheinDepositSettings(SheinDepositMode mode, decimal? percentage)
    {
        Mode = mode;
        Percentage = percentage;
    }

    public SheinDepositMode Mode { get; }

    /// <summary>Percentage of the final price (greater than 0, at most 100). Set only in Percentage mode.</summary>
    public decimal? Percentage { get; }

    public static SheinDepositSettings Manual() => new(SheinDepositMode.Manual, null);

    public static SheinDepositSettings FixedPercentage(decimal percentage) =>
        percentage is > 0 and <= 100
            ? new(SheinDepositMode.Percentage, percentage)
            : throw new ArgumentOutOfRangeException(nameof(percentage), "The deposit percentage must be greater than 0 and at most 100.");
}

/// <summary>Calculates and validates the required deposit for a quoted SHEIN request.</summary>
public sealed class SheinDepositPolicy(SheinDepositSettings settings)
{
    public SheinDepositSettings Settings => settings;

    /// <summary>
    /// Returns the required deposit for a final price. In Manual mode the Admin's amount is required and must be
    /// greater than 0 and not above the price. In Percentage mode the amount is calculated, rounded to 2 decimals,
    /// and an Admin amount is rejected so the configured rule cannot be bypassed.
    /// </summary>
    public Outcome<decimal> RequiredDeposit(decimal finalPrice, decimal? adminAmount)
    {
        if (finalPrice <= 0) return Invalid("invalid_price", "SheinPriceInvalid");

        if (settings.Mode == SheinDepositMode.Percentage)
        {
            if (adminAmount is not null) return Invalid("deposit_is_calculated", "SheinDepositIsCalculated");
            var amount = Math.Round(finalPrice * settings.Percentage!.Value / 100m, 2, MidpointRounding.AwayFromZero);
            // A tiny price can round a small percentage down to 0; a deposit is mandatory, so keep the smallest unit.
            return Outcome<decimal>.Success(Math.Min(finalPrice, Math.Max(amount, 0.01m)));
        }

        if (adminAmount is null) return Invalid("deposit_required", "SheinDepositRequired");
        if (adminAmount <= 0 || adminAmount > finalPrice || decimal.Round(adminAmount.Value, 2) != adminAmount)
            return Invalid("invalid_deposit", "SheinDepositInvalid");
        return Outcome<decimal>.Success(adminAmount.Value);
    }

    private static Outcome<decimal> Invalid(string code, string messageKey) =>
        Outcome<decimal>.Fail(FailureKind.Invalid, code, messageKey);
}
