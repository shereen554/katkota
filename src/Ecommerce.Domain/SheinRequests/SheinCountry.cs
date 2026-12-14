using Ecommerce.Domain.Common;

namespace Ecommerce.Domain.SheinRequests;

/// <summary>
/// A SHEIN store country the Admin buys from, with its currency and the current exchange rate
/// (local currency per 1 unit of <see cref="CurrencyCode"/>). The Admin updates the rate when it changes;
/// quotes and batches keep their own copy, so a later change never alters them.
/// </summary>
public class SheinCountry : IntEntity
{
    public string Name { get; set; } = null!;
    public string CurrencyCode { get; set; } = null!;
    public decimal ExchangeRate { get; set; }
    public bool IsActive { get; set; } = true;
}
