using Ecommerce.Application.Common;
using Ecommerce.Domain.SheinRequests;
using S = Ecommerce.Domain.SheinRequests.SheinRequestStatus;

namespace Ecommerce.Application.SheinRequests;

/// <summary>
/// SHEIN purchase batches (Notion section 15.3). The Admin selects Confirmed requests whose deposit is paid,
/// all from one country, and enters the batch currency rate, the total paid to SHEIN and the shipping once.
/// </summary>
public sealed class SheinBatchesService(ISheinStore store, TimeProvider clock)
{
    public async Task<IReadOnlyList<SheinBatchView>> ListAsync(int skip, int take, CancellationToken ct) =>
        (await store.ListBatchesAsync(skip, take, ct)).Select(SheinViews.Batch).ToArray();

    public async Task<Outcome<SheinBatchDetailsView>> GetAsync(int id, CancellationToken ct) =>
        await store.FindBatchAsync(id, false, ct) is { } b ? await Details(b, ct) : NotFound();

    public async Task<Outcome<SheinBatchDetailsView>> CreateAsync(SheinBatchInput x, CancellationToken ct)
    {
        var ids = (x.RequestIds ?? []).Distinct().ToArray();
        var now = clock.GetUtcNow().UtcDateTime;
        if (ids.Length == 0 || ids.Length > 500 || x.OrderedAt > now || !ValidCosts(x.ExchangeRate, x.TotalPaidToShein, x.TotalShipping))
            return Invalid();

        await using var tx = await store.BeginSerializableAsync(ct);
        var requests = await store.FindRequestsAsync(ids, ct);
        if (requests.Count != ids.Length)
            return Outcome<SheinBatchDetailsView>.Fail(FailureKind.NotFound, "shein_request_not_found", "SheinRequestNotFound");
        if (requests.Select(r => r.CountryId).Distinct().Count() > 1)
            return Outcome<SheinBatchDetailsView>.Fail(FailureKind.Invalid, "batch_mixed_countries", "SheinBatchMixedCountries");
        if (requests.Any(r => r.Status != S.Confirmed || r.BatchId is not null || (r.DepositPaid ?? 0) < r.DepositRequired))
            return Outcome<SheinBatchDetailsView>.Fail(FailureKind.Conflict, "batch_request_not_eligible", "SheinBatchRequestNotEligible");

        var country = requests[0].Country;
        var batch = new SheinBatch
        {
            CountryId = country.Id, Country = country, CurrencyCode = country.CurrencyCode,
            ExchangeRate = x.ExchangeRate ?? country.ExchangeRate, OrderedAt = x.OrderedAt ?? now,
            SheinOrderNumber = Optional(x.SheinOrderNumber), Notes = Optional(x.Notes),
            TotalPaidToShein = x.TotalPaidToShein, TotalShipping = x.TotalShipping
        };
        store.AddBatch(batch);
        foreach (var r in requests)
        {
            r.Batch = batch;
            r.Status = S.OrderedFromShein;
        }
        await store.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return await Details(batch, ct);
    }

    /// <summary>Correct or complete the batch costs (e.g. the shipping invoice arrives later).</summary>
    public async Task<Outcome<SheinBatchDetailsView>> UpdateCostsAsync(int id, SheinBatchCostsInput x, CancellationToken ct)
    {
        if (!ValidCosts(x.ExchangeRate, x.TotalPaidToShein, x.TotalShipping)) return Invalid();
        if (await store.FindBatchAsync(id, true, ct) is not { } b) return NotFound();
        b.ExchangeRate = x.ExchangeRate;
        b.TotalPaidToShein = x.TotalPaidToShein;
        b.TotalShipping = x.TotalShipping;
        b.SheinOrderNumber = Optional(x.SheinOrderNumber);
        b.Notes = Optional(x.Notes);
        await store.SaveAsync(ct);
        return await Details(b, ct);
    }

    /// <summary>The batch arrived: its OrderedFromShein requests become Arrived (failed ones stay failed).</summary>
    public async Task<Outcome<SheinBatchDetailsView>> MarkArrivedAsync(int id, DateTime? arrivedAt, CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        await using var tx = await store.BeginSerializableAsync(ct);
        if (await store.FindBatchAsync(id, true, ct) is not { } b) return NotFound();
        if (b.ArrivedAt is not null)
            return Outcome<SheinBatchDetailsView>.Fail(FailureKind.Conflict, "batch_already_arrived", "SheinBatchAlreadyArrived");
        var at = arrivedAt ?? now;
        if (at > now || at < b.OrderedAt) return Invalid();
        b.ArrivedAt = at;
        foreach (var r in b.Requests.Where(r => r.Status == S.OrderedFromShein))
        {
            r.Status = S.Arrived;
            r.ArrivedAt = at;
        }
        await store.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return await Details(b, ct);
    }

    private async Task<Outcome<SheinBatchDetailsView>> Details(SheinBatch b, CancellationToken ct)
    {
        var emails = await store.CustomerEmailsAsync(b.Requests.Select(r => r.CustomerId).Distinct().ToArray(), ct);
        var perItem = SheinViews.Financials(b).ShippingPerItem;
        var requests = b.Requests.OrderBy(r => r.Id)
            .Select(r => SheinViews.Admin(r, emails.GetValueOrDefault(r.CustomerId), perItem)).ToArray();
        return Outcome<SheinBatchDetailsView>.Success(new(SheinViews.Batch(b), requests));
    }

    private static bool ValidCosts(decimal? rate, decimal? paid, decimal? shipping) =>
        (rate is null || (rate > 0 && decimal.Round(rate.Value, 6) == rate && rate < 1_000_000_000_000m))
        && (paid is null || SheinRequestsService.IsMoney(paid.Value, allowZero: true))
        && (shipping is null || SheinRequestsService.IsMoney(shipping.Value, allowZero: true));

    private static string? Optional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static Outcome<SheinBatchDetailsView> NotFound() =>
        Outcome<SheinBatchDetailsView>.Fail(FailureKind.NotFound, "shein_batch_not_found", "SheinBatchNotFound");
    private static Outcome<SheinBatchDetailsView> Invalid() =>
        Outcome<SheinBatchDetailsView>.Fail(FailureKind.Invalid, "invalid_batch", "SheinBatchInvalid");
}
