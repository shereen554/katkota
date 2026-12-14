using Ecommerce.Application.Common;
using Ecommerce.Domain.Delivery;

namespace Ecommerce.Application.Delivery;

public sealed record DeliveryZoneInput(string Name, decimal Fee, bool IsActive);
public sealed record DeliveryZoneView(int Id, string Name, decimal Fee, bool IsActive, DateTime CreatedAt, DateTime? UpdatedAt);
public sealed record DeliveryZonePublicView(int Id, string Name, decimal Fee);
public sealed record DeliverySettingsView(decimal? FreeDeliveryThreshold, DateTime? UpdatedAt);
/// <summary>What the storefront needs: active governorates with their fee, and the free-delivery threshold (null = off).</summary>
public sealed record DeliveryOptionsView(decimal? FreeDeliveryThreshold, IReadOnlyList<DeliveryZonePublicView> Zones);

public interface IDeliveryStore
{
    Task<IReadOnlyList<DeliveryZone>> ListZonesAsync(bool activeOnly, CancellationToken ct);
    Task<DeliveryZone?> FindZoneAsync(int id, bool tracking, CancellationToken ct);
    void AddZone(DeliveryZone zone);
    void RemoveZone(DeliveryZone zone);
    Task<DeliverySettings> GetSettingsAsync(bool tracking, CancellationToken ct);
    Task SaveAsync(CancellationToken ct);
}

/// <summary>
/// Delivery fees for regular Orders, managed by the Admin: one fee per governorate plus an optional
/// free-delivery threshold. Checkout copies the fee into the Order, so later changes never alter old Orders.
/// </summary>
public sealed class DeliveryService(IDeliveryStore store, TimeProvider clock)
{
    public async Task<DeliveryOptionsView> OptionsAsync(CancellationToken ct) =>
        new((await store.GetSettingsAsync(false, ct)).FreeDeliveryThreshold,
            (await store.ListZonesAsync(true, ct)).Select(z => new DeliveryZonePublicView(z.Id, z.Name, z.Fee)).ToArray());

    public async Task<IReadOnlyList<DeliveryZoneView>> ListZonesAsync(CancellationToken ct) =>
        (await store.ListZonesAsync(false, ct)).Select(View).ToArray();

    public async Task<Outcome<DeliveryZoneView>> GetZoneAsync(int id, CancellationToken ct) =>
        await store.FindZoneAsync(id, false, ct) is { } z ? Outcome<DeliveryZoneView>.Success(View(z)) : NotFound();

    public async Task<Outcome<DeliveryZoneView>> CreateZoneAsync(DeliveryZoneInput x, CancellationToken ct)
    {
        if (Normalize(x) is not { } input) return Invalid();
        var zone = new DeliveryZone();
        Apply(zone, input);
        store.AddZone(zone);
        return await SaveAsync(zone, ct);
    }

    public async Task<Outcome<DeliveryZoneView>> UpdateZoneAsync(int id, DeliveryZoneInput x, CancellationToken ct)
    {
        if (Normalize(x) is not { } input) return Invalid();
        if (await store.FindZoneAsync(id, true, ct) is not { } zone) return NotFound();
        Apply(zone, input);
        return await SaveAsync(zone, ct);
    }

    /// <summary>Soft delete. Addresses that used it must pick another governorate before checkout.</summary>
    public async Task<Outcome<bool>> DeleteZoneAsync(int id, CancellationToken ct)
    {
        if (await store.FindZoneAsync(id, true, ct) is not { } zone)
            return Outcome<bool>.Fail(FailureKind.NotFound, "delivery_zone_not_found", "DeliveryZoneNotFound");
        store.RemoveZone(zone);
        await store.SaveAsync(ct);
        return Outcome<bool>.Success(true);
    }

    public async Task<DeliverySettingsView> GetSettingsAsync(CancellationToken ct)
    {
        var s = await store.GetSettingsAsync(false, ct);
        return new(s.FreeDeliveryThreshold, s.UpdatedAt);
    }

    /// <summary>Set the free-delivery threshold, or null to switch free delivery off.</summary>
    public async Task<Outcome<DeliverySettingsView>> UpdateSettingsAsync(decimal? freeDeliveryThreshold, CancellationToken ct)
    {
        if (freeDeliveryThreshold is { } t && !IsMoney(t, allowZero: false))
            return Outcome<DeliverySettingsView>.Fail(FailureKind.Invalid, "invalid_delivery_settings", "DeliverySettingsInvalid");
        var s = await store.GetSettingsAsync(true, ct);
        s.FreeDeliveryThreshold = freeDeliveryThreshold;
        s.UpdatedAt = clock.GetUtcNow().UtcDateTime;
        await store.SaveAsync(ct);
        return Outcome<DeliverySettingsView>.Success(new(s.FreeDeliveryThreshold, s.UpdatedAt));
    }

    private async Task<Outcome<DeliveryZoneView>> SaveAsync(DeliveryZone zone, CancellationToken ct)
    {
        try { await store.SaveAsync(ct); }
        catch (DuplicateValueException)
        { return Outcome<DeliveryZoneView>.Fail(FailureKind.Conflict, "duplicate_delivery_zone", "DeliveryZoneDuplicate"); }
        return Outcome<DeliveryZoneView>.Success(View(zone));
    }

    private static DeliveryZoneInput? Normalize(DeliveryZoneInput x)
    {
        var name = x.Name?.Trim() ?? "";
        return name.Length is 0 or > 100 || !IsMoney(x.Fee, allowZero: true) ? null : x with { Name = name };
    }

    internal static bool IsMoney(decimal v, bool allowZero) =>
        (allowZero ? v >= 0 : v > 0) && decimal.Round(v, 2) == v && v < 10_000_000_000m;

    private static void Apply(DeliveryZone z, DeliveryZoneInput x) { z.Name = x.Name; z.Fee = x.Fee; z.IsActive = x.IsActive; }
    private static DeliveryZoneView View(DeliveryZone z) => new(z.Id, z.Name, z.Fee, z.IsActive, z.CreatedAt, z.UpdatedAt);
    private static Outcome<DeliveryZoneView> NotFound() =>
        Outcome<DeliveryZoneView>.Fail(FailureKind.NotFound, "delivery_zone_not_found", "DeliveryZoneNotFound");
    private static Outcome<DeliveryZoneView> Invalid() =>
        Outcome<DeliveryZoneView>.Fail(FailureKind.Invalid, "invalid_delivery_zone", "DeliveryZoneInvalid");
}
