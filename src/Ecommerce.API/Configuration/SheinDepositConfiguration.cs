using System.Globalization;
using Ecommerce.Application.SheinRequests;

namespace Ecommerce.API.Configuration;

/// <summary>Reads the fixed SHEIN deposit rule from configuration and fails startup when it is invalid.</summary>
public static class SheinDepositConfiguration
{
    public const string Section = "SheinRequests:Deposit";

    public static SheinDepositSettings Read(IConfiguration configuration)
    {
        var section = configuration.GetSection(Section);
        var modeText = section["Mode"];
        if (string.IsNullOrWhiteSpace(modeText)
            || !Enum.TryParse<SheinDepositMode>(modeText, ignoreCase: true, out var mode)
            || !Enum.IsDefined(mode))
            throw new InvalidOperationException($"{Section}:Mode must be 'Manual' or 'Percentage'.");

        var percentageText = section["Percentage"];
        if (mode == SheinDepositMode.Manual)
        {
            if (!string.IsNullOrWhiteSpace(percentageText))
                throw new InvalidOperationException($"{Section}:Percentage is only used when Mode is 'Percentage'; remove it for 'Manual'.");
            return SheinDepositSettings.Manual();
        }

        if (!decimal.TryParse(percentageText, NumberStyles.Number, CultureInfo.InvariantCulture, out var percentage)
            || percentage is <= 0 or > 100)
            throw new InvalidOperationException($"{Section}:Percentage must be a number greater than 0 and at most 100.");
        return SheinDepositSettings.FixedPercentage(percentage);
    }
}
