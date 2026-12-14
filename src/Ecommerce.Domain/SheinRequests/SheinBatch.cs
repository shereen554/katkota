using Ecommerce.Domain.Common;

namespace Ecommerce.Domain.SheinRequests;

/// <summary>
/// A purchase from SHEIN grouping requests from one country (Notion section 15.3). The currency, the exchange
/// rate for the whole batch, the total paid to SHEIN and the international shipping are entered once here,
/// not on each request.
/// </summary>
public class SheinBatch : IntEntity
{
    public int CountryId { get; set; }
    /// <summary>Copy of the country's currency when the batch was created.</summary>
    public string CurrencyCode { get; set; } = null!;
    /// <summary>Local currency per 1 unit of <see cref="CurrencyCode"/> for the whole batch.</summary>
    public decimal ExchangeRate { get; set; }

    public DateTime OrderedAt { get; set; }
    public string? SheinOrderNumber { get; set; }
    public string? Notes { get; set; }

    /// <summary>Total actually paid to SHEIN, in the batch currency.</summary>
    public decimal? TotalPaidToShein { get; set; }
    /// <summary>Total international shipping, in the batch currency.</summary>
    public decimal? TotalShipping { get; set; }

    public DateTime? ArrivedAt { get; set; }

    public SheinCountry Country { get; set; } = null!;
    public List<SheinRequest> Requests { get; set; } = [];
}
