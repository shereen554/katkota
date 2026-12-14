using Ecommerce.Application.Common;
using Ecommerce.Domain.Customers;

namespace Ecommerce.Application.Customers;

/// <summary>
/// Saved Customer addresses (Notion section 8). A Customer may have several addresses and at most one default.
/// Orders copy the address into OrderAddress, so editing or deleting a saved address never changes old orders.
/// </summary>
public sealed class AddressService(IAddressStore store)
{
    public async Task<IReadOnlyList<AddressView>> ListAsync(Guid userId, CancellationToken ct) =>
        (await store.ListAsync(userId, false, ct)).Select(View).ToArray();

    public async Task<Outcome<AddressView>> GetAsync(Guid userId, Guid addressId, CancellationToken ct) =>
        await store.FindAsync(userId, addressId, false, ct) is { } address
            ? Outcome<AddressView>.Success(View(address))
            : NotFound();

    public async Task<Outcome<AddressView>> CreateAsync(Guid userId, AddressInput input, CancellationToken ct)
    {
        if (Normalize(input) is not { } clean) return Invalid();
        if (await FindZone(clean, ct) is not { } zone) return ZoneInvalid();
        await using var tx = await store.BeginSerializableAsync(ct);
        var existing = await store.ListAsync(userId, true, ct);
        // The first saved address becomes the default automatically.
        var makeDefault = clean.IsDefault || existing.All(x => !x.IsDefault);
        if (makeDefault) await ClearDefaultAsync(existing, null, ct);

        var address = new Address { UserId = userId };
        Apply(address, clean);
        address.DeliveryZone = zone;
        address.IsDefault = makeDefault;
        store.Add(address);
        await store.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return Outcome<AddressView>.Success(View(address));
    }

    public async Task<Outcome<AddressView>> UpdateAsync(Guid userId, Guid addressId, AddressInput input, CancellationToken ct)
    {
        if (Normalize(input) is not { } clean) return Invalid();
        if (await FindZone(clean, ct) is not { } zone) return ZoneInvalid();
        await using var tx = await store.BeginSerializableAsync(ct);
        var existing = await store.ListAsync(userId, true, ct);
        var address = existing.FirstOrDefault(x => x.Id == addressId);
        if (address is null) return NotFound();

        // The default can be moved to another address, but not removed by un-checking it.
        var makeDefault = clean.IsDefault || address.IsDefault;
        if (makeDefault && !address.IsDefault) await ClearDefaultAsync(existing, address.Id, ct);

        Apply(address, clean);
        address.DeliveryZone = zone;
        address.IsDefault = makeDefault;
        await store.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return Outcome<AddressView>.Success(View(address));
    }

    public async Task<Outcome<bool>> DeleteAsync(Guid userId, Guid addressId, CancellationToken ct)
    {
        await using var tx = await store.BeginSerializableAsync(ct);
        var existing = await store.ListAsync(userId, true, ct);
        var address = existing.FirstOrDefault(x => x.Id == addressId);
        if (address is null) return Outcome<bool>.Fail(FailureKind.NotFound, "address_not_found", "AddressNotFound");

        var wasDefault = address.IsDefault;
        address.IsDefault = false;
        store.Remove(address);
        await store.SaveAsync(ct);

        // Keep one default while addresses remain: promote the most recently created one.
        if (wasDefault && existing.Where(x => x.Id != addressId)
                .OrderByDescending(x => x.CreatedAt).FirstOrDefault() is { } next)
        {
            next.IsDefault = true;
            await store.SaveAsync(ct);
        }
        await tx.CommitAsync(ct);
        return Outcome<bool>.Success(true);
    }

    // Two saves: clear the old default before setting the new one, so the unique default index is never violated.
    private async Task ClearDefaultAsync(IEnumerable<Address> addresses, Guid? except, CancellationToken ct)
    {
        var changed = false;
        foreach (var x in addresses.Where(x => x.IsDefault && x.Id != except))
        {
            x.IsDefault = false;
            changed = true;
        }
        if (changed) await store.SaveAsync(ct);
    }

    private static AddressInput? Normalize(AddressInput x)
    {
        static string? Optional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        var clean = new AddressInput(Optional(x.Title), x.FullName?.Trim() ?? "", x.Phone?.Trim() ?? "",
            x.Country?.Trim() ?? "", x.City?.Trim() ?? "", Optional(x.Area), x.Street?.Trim() ?? "",
            Optional(x.Building), Optional(x.Floor), Optional(x.Apartment), x.IsDefault, x.DeliveryZoneId);
        return new[] { clean.FullName, clean.Phone, clean.Country, clean.City, clean.Street }
            .Any(string.IsNullOrEmpty) ? null : clean;
    }

    private static void Apply(Address a, AddressInput x)
    {
        a.Title = x.Title; a.FullName = x.FullName; a.Phone = x.Phone; a.Country = x.Country; a.City = x.City;
        a.Area = x.Area; a.Street = x.Street; a.Building = x.Building; a.Floor = x.Floor; a.Apartment = x.Apartment;
        a.DeliveryZoneId = x.DeliveryZoneId;
    }

    /// <summary>The governorate (delivery zone) is required and must be active; it decides the delivery fee.</summary>
    private async Task<Ecommerce.Domain.Delivery.DeliveryZone?> FindZone(AddressInput x, CancellationToken ct) =>
        x.DeliveryZoneId is { } id ? await store.FindActiveZoneAsync(id, ct) : null;

    private static Outcome<AddressView> ZoneInvalid() =>
        Outcome<AddressView>.Fail(FailureKind.Invalid, "invalid_delivery_zone", "AddressDeliveryZoneInvalid");

    private static Outcome<AddressView> NotFound() =>
        Outcome<AddressView>.Fail(FailureKind.NotFound, "address_not_found", "AddressNotFound");
    private static Outcome<AddressView> Invalid() =>
        Outcome<AddressView>.Fail(FailureKind.Invalid, "invalid_address", "AddressRequiredFields");

    private static AddressView View(Address x) => new(x.Id, x.Title, x.FullName, x.Phone, x.Country, x.City,
        x.Area, x.Street, x.Building, x.Floor, x.Apartment, x.IsDefault, x.CreatedAt, x.UpdatedAt,
        x.DeliveryZoneId, x.DeliveryZone?.Name);
}
