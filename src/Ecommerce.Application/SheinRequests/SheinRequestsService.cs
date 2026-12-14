using Ecommerce.Application.Common;
using Ecommerce.Domain.SheinRequests;
using S = Ecommerce.Domain.SheinRequests.SheinRequestStatus;

namespace Ecommerce.Application.SheinRequests;

/// <summary>
/// SHEIN requests (Notion section 15): the Customer submits, the Admin quotes, the Customer accepts or rejects,
/// the Admin records the deposit, then batches move requests to OrderedFromShein/Arrived, and each request is
/// delivered or fails (with a deposit refund).
/// </summary>
public sealed class SheinRequestsService(ISheinStore store, SheinDepositPolicy deposits, Chat.ChatService chat, TimeProvider clock)
{
    public const int MaxImages = 5;

    // ---------- Customer ----------

    public async Task<Outcome<SheinCustomerRequestView>> CreateAsync(Guid customerId, SheinRequestInput input, CancellationToken ct)
    {
        if (input.Quantity is < 1 or > 1000 || string.IsNullOrWhiteSpace(input.ContactName) || string.IsNullOrWhiteSpace(input.ContactPhone))
            return Fail<SheinCustomerRequestView>(FailureKind.Invalid, "invalid_shein_request", "SheinRequestInvalid");
        if (!IsHttps(input.ProductUrl))
            return Fail<SheinCustomerRequestView>(FailureKind.Invalid, "invalid_product_url", "SheinProductUrlInvalid");
        var images = (input.ImageUrls ?? []).Select(x => x?.Trim() ?? "").ToArray();
        if (images.Length is < 1 or > MaxImages || !images.All(IsHttps))
            return Fail<SheinCustomerRequestView>(FailureKind.Invalid, "invalid_images", "SheinImagesInvalid");
        if (await store.FindCountryAsync(input.CountryId, false, ct) is not { IsActive: true } country)
            return Fail<SheinCustomerRequestView>(FailureKind.Invalid, "shein_country_unavailable", "SheinCountryUnavailable");

        var request = new SheinRequest
        {
            CustomerId = customerId, CountryId = country.Id, ProductUrl = input.ProductUrl.Trim(),
            Size = Optional(input.Size), Color = Optional(input.Color), Quantity = input.Quantity,
            Notes = Optional(input.Notes), ContactName = input.ContactName.Trim(), ContactPhone = input.ContactPhone.Trim(),
            Images = images.Select((url, i) => new SheinRequestImage { Url = url, SortOrder = i }).ToList()
        };
        store.AddRequest(request);
        await store.SaveAsync(ct);
        request.Country = country;
        return Outcome<SheinCustomerRequestView>.Success(SheinViews.Customer(request));
    }

    public async Task<IReadOnlyList<SheinCustomerRequestView>> ListMineAsync(Guid customerId, SheinRequestStatus? status,
        int skip, int take, CancellationToken ct) =>
        (await store.ListRequestsAsync(customerId, new(status, null, null, null), skip, take, ct)).Select(SheinViews.Customer).ToArray();

    public async Task<Outcome<SheinCustomerRequestView>> GetMineAsync(Guid customerId, int id, CancellationToken ct) =>
        await store.FindRequestAsync(id, customerId, false, ct) is { } r
            ? Outcome<SheinCustomerRequestView>.Success(SheinViews.Customer(r)) : NotFound<SheinCustomerRequestView>();

    /// <summary>The Customer accepts a valid quote and picks a saved address, which is copied into the request.</summary>
    public async Task<Outcome<SheinCustomerRequestView>> AcceptAsync(Guid customerId, int id, Guid addressId, CancellationToken ct)
    {
        if (await store.FindRequestAsync(id, customerId, true, ct) is not { } r) return NotFound<SheinCustomerRequestView>();
        if (r.Status != S.Quoted) return InvalidStatus<SheinCustomerRequestView>();
        var now = Now;
        if (r.QuoteExpiresAt <= now)
            return Fail<SheinCustomerRequestView>(FailureKind.Conflict, "quote_expired", "SheinQuoteExpired");
        if (await store.FindAddressAsync(customerId, addressId, ct) is not { } a)
            return Fail<SheinCustomerRequestView>(FailureKind.NotFound, "address_not_found", "AddressNotFound");

        r.DeliveryAddress = new SheinDeliveryAddress
        {
            FullName = a.FullName, Phone = a.Phone, Country = a.Country, City = a.City, Area = a.Area,
            Street = a.Street, Building = a.Building, Floor = a.Floor, Apartment = a.Apartment
        };
        r.Status = S.Confirmed;
        r.ConfirmedAt = now;
        await store.SaveAsync(ct);
        return Outcome<SheinCustomerRequestView>.Success(SheinViews.Customer(r));
    }

    public async Task<Outcome<SheinCustomerRequestView>> RejectAsync(Guid customerId, int id, CancellationToken ct)
    {
        if (await store.FindRequestAsync(id, customerId, true, ct) is not { } r) return NotFound<SheinCustomerRequestView>();
        if (r.Status != S.Quoted) return InvalidStatus<SheinCustomerRequestView>();
        r.Status = S.Rejected;
        r.RejectedAt = Now;
        await store.SaveAsync(ct);
        return Outcome<SheinCustomerRequestView>.Success(SheinViews.Customer(r));
    }

    /// <summary>
    /// Cancel before the request is ordered from SHEIN. Once a deposit is recorded the Customer cannot cancel
    /// here: whether that deposit is refunded on cancellation is not decided yet.
    /// </summary>
    public async Task<Outcome<SheinCustomerRequestView>> CancelAsync(Guid customerId, int id, CancellationToken ct)
    {
        if (await store.FindRequestAsync(id, customerId, true, ct) is not { } r) return NotFound<SheinCustomerRequestView>();
        if (r.Status is not (S.Submitted or S.Quoted or S.Confirmed)) return InvalidStatus<SheinCustomerRequestView>();
        if (r.DepositPaid is not null)
            return Fail<SheinCustomerRequestView>(FailureKind.Conflict, "deposit_paid", "SheinDepositAlreadyPaid");
        r.Status = S.Cancelled;
        r.CancelledAt = Now;
        await store.SaveAsync(ct);
        return Outcome<SheinCustomerRequestView>.Success(SheinViews.Customer(r));
    }

    // ---------- Admin ----------

    public async Task<IReadOnlyList<SheinAdminRequestView>> ListAsync(SheinRequestFilter filter, int skip, int take, CancellationToken ct)
    {
        var requests = await store.ListRequestsAsync(null, filter, skip, take, ct);
        var emails = await store.CustomerEmailsAsync(requests.Select(r => r.CustomerId).Distinct().ToArray(), ct);
        var batchItems = await store.BatchItemCountsAsync(
            requests.Where(r => r.BatchId is not null).Select(r => r.BatchId!.Value).Distinct().ToArray(), ct);
        return requests.Select(r => SheinViews.Admin(r, emails.GetValueOrDefault(r.CustomerId),
            r.Batch is { } b ? SheinViews.ShippingPerItem(b.TotalShipping, batchItems.GetValueOrDefault(b.Id)) : null))
            .ToArray();
    }

    public async Task<Outcome<SheinAdminRequestView>> GetAsync(int id, CancellationToken ct) =>
        await store.FindRequestAsync(id, null, false, ct) is { } r ? await AdminView(r, ct) : NotFound<SheinAdminRequestView>();

    /// <summary>
    /// Price a request (again) while it is Submitted or Quoted. The Customer price per item must be greater than
    /// the SHEIN price converted with the country's current exchange rate; that rate is kept on the request.
    /// </summary>
    public async Task<Outcome<SheinAdminRequestView>> QuoteAsync(int id, SheinQuoteInput x, CancellationToken ct)
    {
        if (await store.FindRequestAsync(id, null, true, ct) is not { } r) return NotFound<SheinAdminRequestView>();
        if (r.Status is not (S.Submitted or S.Quoted)) return InvalidStatus<SheinAdminRequestView>();
        var now = Now;
        if (!IsMoney(x.SheinUnitPrice) || !IsMoney(x.UnitPrice) || !IsMoney(x.LocalShippingFee, allowZero: true)
            || x.QuoteExpiresAt <= now)
            return Fail<SheinAdminRequestView>(FailureKind.Invalid, "invalid_quote", "SheinQuoteInvalid");

        var rate = r.Country.ExchangeRate;
        if (x.UnitPrice <= x.SheinUnitPrice * rate)
            return Fail<SheinAdminRequestView>(FailureKind.Invalid, "price_below_cost", "SheinPriceBelowCost");

        var total = x.UnitPrice * r.Quantity + x.LocalShippingFee;
        var deposit = deposits.RequiredDeposit(total, x.Deposit);
        if (deposit.Error is { } e) return Outcome<SheinAdminRequestView>.Fail(e.Kind, e.Code, e.MessageKey);

        r.SheinUnitPrice = x.SheinUnitPrice;
        r.UnitPrice = x.UnitPrice;
        r.LocalShippingFee = x.LocalShippingFee;
        r.DepositRequired = deposit.Value;
        r.QuoteExchangeRate = rate;
        r.QuotedAt = now;
        r.QuoteExpiresAt = x.QuoteExpiresAt;
        r.Status = S.Quoted;
        await store.SaveAsync(ct);
        // The quote also appears in the request's chat as a card the Customer accepts or rejects (Notion 15.5).
        await chat.PostSheinQuoteAsync(r, ct);
        return await AdminView(r, ct);
    }

    /// <summary>Record the deposit the Customer paid outside the system. Allowed while Confirmed (before a batch).</summary>
    public async Task<Outcome<SheinAdminRequestView>> RecordDepositAsync(int id, SheinDepositPaymentInput x, CancellationToken ct)
    {
        if (await store.FindRequestAsync(id, null, true, ct) is not { } r) return NotFound<SheinAdminRequestView>();
        if (r.Status != S.Confirmed) return InvalidStatus<SheinAdminRequestView>();
        var now = Now;
        if (!IsMoney(x.Amount) || x.Amount > r.Total || x.PaidAt > now)
            return Fail<SheinAdminRequestView>(FailureKind.Invalid, "invalid_deposit_payment", "SheinDepositPaymentInvalid");
        r.DepositPaid = x.Amount;
        r.DepositPaidAt = x.PaidAt ?? now;
        r.DepositPaymentMethod = Optional(x.PaymentMethod);
        r.DepositNote = Optional(x.Note);
        await store.SaveAsync(ct);
        return await AdminView(r, ct);
    }

    public async Task<Outcome<SheinAdminRequestView>> DeliverAsync(int id, CancellationToken ct)
    {
        if (await store.FindRequestAsync(id, null, true, ct) is not { } r) return NotFound<SheinAdminRequestView>();
        if (r.Status != S.Arrived) return InvalidStatus<SheinAdminRequestView>();
        r.Status = S.Delivered;
        r.DeliveredAt = Now;
        await store.SaveAsync(ct);
        return await AdminView(r, ct);
    }

    /// <summary>Mark an ordered or arrived request as failed. A paid deposit becomes a pending refund.</summary>
    public async Task<Outcome<SheinAdminRequestView>> FailAsync(int id, SheinFailureInput x, CancellationToken ct)
    {
        if (!Enum.IsDefined(x.Reason))
            return Fail<SheinAdminRequestView>(FailureKind.Invalid, "invalid_failure", "SheinFailureInvalid");
        if (await store.FindRequestAsync(id, null, true, ct) is not { } r) return NotFound<SheinAdminRequestView>();
        if (r.Status is not (S.OrderedFromShein or S.Arrived)) return InvalidStatus<SheinAdminRequestView>();
        r.Status = S.Failed;
        r.FailureReason = x.Reason;
        r.FailureNote = Optional(x.Note);
        r.FailedAt = Now;
        r.RefundStatus = r.DepositPaid is > 0 ? SheinRefundStatus.Pending : null;
        await store.SaveAsync(ct);
        return await AdminView(r, ct);
    }

    /// <summary>Record that the deposit of a failed request was refunded in full.</summary>
    public async Task<Outcome<SheinAdminRequestView>> RecordRefundAsync(int id, SheinRefundInput x, CancellationToken ct)
    {
        if (await store.FindRequestAsync(id, null, true, ct) is not { } r) return NotFound<SheinAdminRequestView>();
        if (r.RefundStatus != SheinRefundStatus.Pending)
            return Fail<SheinAdminRequestView>(FailureKind.Conflict, "refund_not_pending", "SheinRefundNotPending");
        var now = Now;
        if (x.RefundedAt > now)
            return Fail<SheinAdminRequestView>(FailureKind.Invalid, "invalid_refund", "SheinRefundInvalid");
        r.RefundStatus = SheinRefundStatus.Refunded;
        r.RefundedAt = x.RefundedAt ?? now;
        r.RefundNote = Optional(x.Note);
        await store.SaveAsync(ct);
        return await AdminView(r, ct);
    }

    // ---------- helpers ----------

    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    private async Task<Outcome<SheinAdminRequestView>> AdminView(SheinRequest r, CancellationToken ct)
    {
        var emails = await store.CustomerEmailsAsync([r.CustomerId], ct);
        return Outcome<SheinAdminRequestView>.Success(SheinViews.Admin(r, emails.GetValueOrDefault(r.CustomerId), PerItem(r)));
    }

    /// <summary>Shipping per item of the request's batch (the store loads the batch with its requests).</summary>
    private static decimal? PerItem(SheinRequest r) => r.Batch is { } b ? SheinViews.Financials(b).ShippingPerItem : null;

    internal static bool IsMoney(decimal value, bool allowZero = false) =>
        (allowZero ? value >= 0 : value > 0) && decimal.Round(value, 2) == value && value < 10_000_000_000m;

    private static bool IsHttps(string? url) =>
        url is { Length: <= 2000 } && Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps;

    private static string? Optional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static Outcome<T> Fail<T>(FailureKind kind, string code, string key) => Outcome<T>.Fail(kind, code, key);
    private static Outcome<T> NotFound<T>() => Fail<T>(FailureKind.NotFound, "shein_request_not_found", "SheinRequestNotFound");
    private static Outcome<T> InvalidStatus<T>() => Fail<T>(FailureKind.Conflict, "invalid_status", "SheinInvalidStatus");
}
