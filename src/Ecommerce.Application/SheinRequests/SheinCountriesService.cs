using Ecommerce.Application.Common;
using Ecommerce.Domain.SheinRequests;

namespace Ecommerce.Application.SheinRequests;

/// <summary>SHEIN countries with their currency and current exchange rate, managed by the Admin.</summary>
public sealed class SheinCountriesService(ISheinStore store)
{
    public async Task<IReadOnlyList<SheinCountryView>> ListAsync(CancellationToken ct) =>
        (await store.ListCountriesAsync(false, ct)).Select(SheinViews.Country).ToArray();

    public async Task<IReadOnlyList<SheinCountryPublicView>> ListActiveAsync(CancellationToken ct) =>
        (await store.ListCountriesAsync(true, ct)).Select(SheinViews.PublicCountry).ToArray();

    public async Task<Outcome<SheinCountryView>> GetAsync(int id, CancellationToken ct) =>
        await store.FindCountryAsync(id, false, ct) is { } c ? Outcome<SheinCountryView>.Success(SheinViews.Country(c)) : NotFound();

    public async Task<Outcome<SheinCountryView>> CreateAsync(SheinCountryInput input, CancellationToken ct)
    {
        if (Normalize(input) is not { } x) return Invalid();
        var country = new SheinCountry();
        Apply(country, x);
        store.AddCountry(country);
        return await SaveAsync(country, ct);
    }

    public async Task<Outcome<SheinCountryView>> UpdateAsync(int id, SheinCountryInput input, CancellationToken ct)
    {
        if (Normalize(input) is not { } x) return Invalid();
        if (await store.FindCountryAsync(id, true, ct) is not { } country) return NotFound();
        Apply(country, x);
        return await SaveAsync(country, ct);
    }

    private async Task<Outcome<SheinCountryView>> SaveAsync(SheinCountry country, CancellationToken ct)
    {
        try { await store.SaveAsync(ct); }
        catch (DuplicateValueException)
        { return Outcome<SheinCountryView>.Fail(FailureKind.Conflict, "duplicate_shein_country", "SheinCountryDuplicate"); }
        return Outcome<SheinCountryView>.Success(SheinViews.Country(country));
    }

    private static SheinCountryInput? Normalize(SheinCountryInput x)
    {
        var name = x.Name?.Trim() ?? "";
        var currency = x.CurrencyCode?.Trim().ToUpperInvariant() ?? "";
        return name.Length is 0 or > 100 || currency.Length != 3 || !currency.All(c => c is >= 'A' and <= 'Z')
            || x.ExchangeRate <= 0 || decimal.Round(x.ExchangeRate, 6) != x.ExchangeRate || x.ExchangeRate >= 1_000_000_000_000m
            ? null : x with { Name = name, CurrencyCode = currency };
    }

    private static void Apply(SheinCountry c, SheinCountryInput x)
    {
        c.Name = x.Name; c.CurrencyCode = x.CurrencyCode; c.ExchangeRate = x.ExchangeRate; c.IsActive = x.IsActive;
    }

    private static Outcome<SheinCountryView> NotFound() =>
        Outcome<SheinCountryView>.Fail(FailureKind.NotFound, "shein_country_not_found", "SheinCountryNotFound");
    private static Outcome<SheinCountryView> Invalid() =>
        Outcome<SheinCountryView>.Fail(FailureKind.Invalid, "invalid_shein_country", "SheinCountryInvalid");
}
