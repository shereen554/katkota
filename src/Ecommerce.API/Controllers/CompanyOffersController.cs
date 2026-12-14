using Ecommerce.API.Contracts;
using Ecommerce.Application.Catalog;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace Ecommerce.API.Controllers;

[ApiController]
[Route("api/companies/{companyId:int}/products/{productId:int}/offers")]
[Authorize(Policy = "CurrentCompany")]
public sealed class CompanyOffersController(CompanyOffersService offers, IStringLocalizer<SharedResource> text)
    : ApplicationControllerBase(text)
{
    [HttpGet]
    [EndpointSummary("List this Company's offers for a product")]
    [EndpointDescription("The Company's price, stock and discount for each variant of the product that it sells, sorted by SKU.")]
    [ProducesResponseType(typeof(CompanyOfferView[]), 200)]
    public async Task<IActionResult> List(int companyId, int productId, CancellationToken ct) =>
        Ok(await offers.ListAsync(companyId, productId, ct));

    [HttpPut("{variantId:guid}")]
    [EndpointSummary("Create or replace this Company's offer (price, stock, discount)")]
    [EndpointDescription("Sets the Company's base price and stock for one variant, plus an optional discount. PUT replaces the whole offer: always send price and stockQuantity, and send the discount fields again to keep a discount (omitting discountPrice removes it).\n\n" +
        "**Discount**: the Company enters the new price in discountPrice; the system calculates discountPercent. Dates are optional: no discountStartsAt = starts now; no discountEndsAt = until removed. Customers then see price = discountPrice and originalPrice = price.\n\n" +
        "**Errors** (400 {code,message}): invalid_discount_price (not above 0, not lower than price, or more than 2 decimals), discount_price_required (dates sent without discountPrice), invalid_discount_period (end not after start), discount_already_ended (end in the past), invalid_company_variant (variant not in this product, or the product's Brand is not linked to this Company).")]
    [ProducesResponseType(typeof(CompanyOfferView), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    public async Task<IActionResult> Upsert(int companyId, int productId, Guid variantId,
        CompanyOfferRequest request, CancellationToken ct)
    {
        var result = await offers.UpsertAsync(companyId, productId, variantId,
            new(request.Price, request.StockQuantity, request.IsActive, request.DiscountPrice,
                request.DiscountStartsAt?.UtcDateTime, request.DiscountEndsAt?.UtcDateTime), ct);
        return result.Error is { } error ? FailureResponse(error) : Ok(result.Value);
    }

    [HttpDelete("{variantId:guid}")]
    [EndpointSummary("Remove this Company's offer for a variant")]
    [EndpointDescription("Stops this Company selling the variant; it is also removed from Customers' carts. Returns 404 company_offer_not_found when there is no offer. To remove only a discount, PUT the offer without discountPrice instead.")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ApiErrorResponse), 404)]
    public async Task<IActionResult> Delete(int companyId, int productId, Guid variantId, CancellationToken ct)
    {
        var result = await offers.DeleteAsync(companyId, productId, variantId, ct);
        return result.Error is { } error ? FailureResponse(error) : NoContent();
    }
}
