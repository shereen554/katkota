using Ecommerce.Application.Carts;
using Ecommerce.Application.Common;
using Ecommerce.Application.Delivery;
using Ecommerce.Domain.Enums;
using Ecommerce.Domain.Orders;
using static Ecommerce.Application.Orders.OrderRules;

namespace Ecommerce.Application.Orders;

/// <summary>
/// Customer side of Orders (Notion sections 8–10): checkout from the cart with Cash on Delivery, my Orders,
/// cancel before confirmation, and the choice to wait for or remove an item with a reported problem.
/// </summary>
public sealed class OrdersService(IOrderStore store, ICartStore carts, IDeliveryStore delivery,
    TimeProvider clock)
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    /// <summary>
    /// Creates one Order from the whole cart, even across Companies, with one part per Company. Stock is checked
    /// and reduced in the same serializable transaction, prices are copied (including an active discount), the
    /// address is copied, and the cart lines are deleted.
    /// </summary>
    public async Task<Outcome<CustomerOrderView>> CheckoutAsync(Guid userId, CheckoutInput input, CancellationToken ct)
    {
        await using var tx = await store.BeginTransactionAsync(ct);
        var cart = await carts.FindByUserAsync(userId, true, ct);
        if (cart is null || cart.Items.Count == 0) return Fail<CustomerOrderView>(FailureKind.Conflict, "cart_empty", "OrderCartEmpty");
        if (await store.FindAddressAsync(userId, input.AddressId, ct) is not { } address)
            return Fail<CustomerOrderView>(FailureKind.NotFound, "address_not_found", "AddressNotFound");
        if (address.DeliveryZone is not { IsActive: true } zone)
            return Fail<CustomerOrderView>(FailureKind.Invalid, "address_zone_required", "AddressDeliveryZoneRequired");

        var lines = cart.Items.OrderBy(x => x.CreatedAt).ThenBy(x => x.Id).ToArray();
        if (lines.Any(x => !CartService.IsPurchasable(x.Offer)))
            return Fail<CustomerOrderView>(FailureKind.Conflict, "offer_unavailable", "CartOfferUnavailable");
        if (lines.Any(x => x.Quantity > x.Offer.StockQuantity))
            return Fail<CustomerOrderView>(FailureKind.Conflict, "insufficient_stock", "CartInsufficientStock");

        // Final stock check: reserve every line atomically. If one fails (someone bought the last units first),
        // nothing is committed, so the lines already reserved are rolled back with the transaction.
        foreach (var line in lines)
            if (!await store.TryReserveStockAsync(line.Offer.CompanyId, line.Offer.ProductVariantId, line.Quantity, Now, ct))
                return Fail<CustomerOrderView>(FailureKind.Conflict, "insufficient_stock", "CartInsufficientStock");

        var now = Now;
        var number = await store.NextOrderNumberAsync(ct);
        var order = new Order
        {
            UserId = userId, OrderNumber = $"ORD-{number:D6}", Status = OrderStatus.Pending, Notes = Optional(input.Notes),
            ShippingAddress = new OrderAddress
            {
                FullName = address.FullName, Phone = address.Phone, Country = address.Country, City = address.City,
                Area = address.Area, Street = address.Street, Building = address.Building, Floor = address.Floor,
                Apartment = address.Apartment, Governorate = zone.Name
            }
        };

        foreach (var line in lines)
        {
            var offer = line.Offer;
            var variant = offer.ProductVariant;
            var unit = offer.EffectivePrice(now);
            var options = variant.AttributeValues.OrderBy(a => a.AttributeValue.AttributeDefinition.Name)
                .Select(a => $"{a.AttributeValue.AttributeDefinition.Name}: {a.AttributeValue.Value}").ToArray();
            order.Items.Add(new OrderItem
            {
                ProductVariantId = variant.Id, CompanyId = offer.CompanyId, ProductName = variant.Product.Name,
                VariantDescription = options.Length == 0 ? null : string.Join(", ", options), Sku = variant.Sku,
                CompanyName = offer.Company.Name, UnitPrice = unit,
                OriginalUnitPrice = offer.HasActiveDiscount(now) ? offer.Price : null,
                Quantity = line.Quantity, Total = unit * line.Quantity
            });
        }

        // One part per Company, in the order the Customer added them: ORD-000123-A, -B, ...
        var companies = lines.Select(x => x.Offer.Company).DistinctBy(c => c.Id).ToArray();
        for (var i = 0; i < companies.Length; i++)
            order.Shipments.Add(new Shipment
            {
                CompanyId = companies[i].Id, Company = companies[i], Reference = $"{order.OrderNumber}-{OrderViews.Suffix(i)}"
            });

        order.Subtotal = order.Items.Sum(x => x.Total);
        // The fee is copied now: later fee or threshold changes, or removed items, never change this Order's fee.
        order.ShippingCost = (await delivery.GetSettingsAsync(false, ct)).FeeFor(zone, order.Subtotal);
        order.Total = order.Subtotal + order.ShippingCost;
        order.Payment = new Payment { Method = PaymentMethod.CashOnDelivery, Status = PaymentStatus.Pending, Amount = order.Total };
        store.AddOrder(order);
        OrderHistory(store, order, userId, "Order placed");
        foreach (var line in lines) carts.RemoveItem(line);

        await store.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return Outcome<CustomerOrderView>.Success(OrderViews.Customer(order));
    }

    /// <summary>Totals the checkout screen shows for the current cart and the chosen address. Changes nothing.</summary>
    public async Task<Outcome<CheckoutPreviewView>> PreviewAsync(Guid userId, Guid addressId, CancellationToken ct)
    {
        if (await store.FindAddressAsync(userId, addressId, ct) is not { } address)
            return Fail<CheckoutPreviewView>(FailureKind.NotFound, "address_not_found", "AddressNotFound");
        var settings = await delivery.GetSettingsAsync(false, ct);
        var cart = await carts.FindByUserAsync(userId, false, ct);
        var now = Now;
        var lines = cart?.Items.ToArray() ?? [];
        var itemsTotal = lines.Where(x => CartService.IsPurchasable(x.Offer)).Sum(x => x.Offer.EffectivePrice(now) * x.Quantity);
        var ready = lines.Length > 0 && lines.All(x => CartService.IsPurchasable(x.Offer) && x.Quantity <= x.Offer.StockQuantity);
        var zone = address.DeliveryZone is { IsActive: true } z ? z : null;
        decimal? fee = zone is null ? null : settings.FeeFor(zone, itemsTotal);
        decimal? toFree = settings.FreeDeliveryThreshold is { } t && itemsTotal < t ? t - itemsTotal : null;
        return Outcome<CheckoutPreviewView>.Success(new(itemsTotal, fee, itemsTotal + fee, zone?.Name,
            settings.FreeDeliveryThreshold, fee == 0 && zone is { Fee: > 0 }, toFree, ready && zone is not null));
    }

    public async Task<IReadOnlyList<CustomerOrderView>> ListMineAsync(Guid userId, OrderStatus? status, int skip, int take, CancellationToken ct) =>
        (await store.ListOrdersAsync(userId, new(status, false, null, null, null), Now, skip, take, ct)).Select(OrderViews.Customer).ToArray();

    public async Task<Outcome<CustomerOrderView>> GetMineAsync(Guid userId, Guid orderId, CancellationToken ct) =>
        await store.FindOrderAsync(orderId, userId, false, ct) is { } o
            ? Outcome<CustomerOrderView>.Success(OrderViews.Customer(o)) : OrderNotFound<CustomerOrderView>();

    /// <summary>The Customer may cancel only before the Admin confirms the Order. Stock is returned.</summary>
    public async Task<Outcome<CustomerOrderView>> CancelAsync(Guid userId, Guid orderId, CancellationToken ct)
    {
        await using var tx = await store.BeginTransactionAsync(ct);
        if (await store.FindOrderAsync(orderId, userId, true, ct) is not { } order) return OrderNotFound<CustomerOrderView>();
        if (order.Status != OrderStatus.Pending) return InvalidStatus<CustomerOrderView>();
        await AdminOrdersService.CancelCoreAsync(store, order, userId, "Cancelled by the Customer", Now, ct);
        await store.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return Outcome<CustomerOrderView>.Success(OrderViews.Customer(order));
    }

    /// <summary>
    /// After a problem is reported the Customer chooses: Wait (the item stays and the Order waits) or Remove (the
    /// item leaves the Order and the totals drop). A waiting Customer can still choose Remove later. Without an
    /// answer the item stays and the Order waits.
    /// </summary>
    public async Task<Outcome<CustomerOrderView>> DecideAsync(Guid userId, Guid orderId, Guid itemId,
        CustomerItemDecision decision, CancellationToken ct)
    {
        if (!Enum.IsDefined(decision)) return Fail<CustomerOrderView>(FailureKind.Invalid, "invalid_decision", "OrderDecisionInvalid");
        await using var tx = await store.BeginTransactionAsync(ct);
        if (await store.FindOrderAsync(orderId, userId, true, ct) is not { } order) return OrderNotFound<CustomerOrderView>();
        if (order.Items.FirstOrDefault(i => i.Id == itemId) is not { } item) return ItemNotFound<CustomerOrderView>();
        var allowed = item.Status == OrderItemStatus.ProblemReported ||
            (item.Status == OrderItemStatus.CustomerWaiting && decision == CustomerItemDecision.Remove);
        if (!OrderViews.IsActiveOrder(order) || !allowed) return InvalidStatus<CustomerOrderView>();

        var now = Now;
        item.CustomerDecidedAt = now;
        if (decision == CustomerItemDecision.Wait)
        {
            item.Status = OrderItemStatus.CustomerWaiting;
            OrderHistory(store, order, userId, $"Customer chose to wait for {item.ProductName}");
        }
        else
        {
            // The Company reported it unavailable, so its stock is not returned.
            item.Status = OrderItemStatus.Removed;
            OrderHistory(store, order, userId, $"Customer removed {item.ProductName}");
            Recalculate(store, order, userId, now);
        }
        await store.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return Outcome<CustomerOrderView>.Success(OrderViews.Customer(order));
    }
}
