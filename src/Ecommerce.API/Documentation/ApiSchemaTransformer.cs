using Ecommerce.API.Contracts;
using Ecommerce.Application.Carts;
using Ecommerce.Application.Catalog;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Ecommerce.API.Documentation;

/// <summary>Field descriptions for frontend developers on response/request models that have none.</summary>
public sealed class ApiSchemaTransformer : IOpenApiSchemaTransformer
{
    private static readonly Dictionary<Type, Dictionary<string, string>> Fields = new()
    {
        [typeof(ApiErrorResponse)] = new()
        {
            ["code"] = "Stable error code for program checks, e.g. validation_failed, insufficient_stock, unauthorized. Never changes with the language.",
            ["message"] = "Text to show the user, in the Accept-Language language (ar or en).",
            ["traceId"] = "Request id. Show it or send it to support; it matches the server error log.",
            ["errors"] = "Invalid fields (mostly with code validation_failed). Empty when the error is not about one field.",
            ["retryAfterSeconds"] = "Only with 429: seconds to wait before trying again (same as the Retry-After header).",
        },
        [typeof(ApiFieldError)] = new()
        {
            ["field"] = "JSON name of the invalid field as sent (camelCase), e.g. phone or items[0].quantity. Null when the problem is the whole body.",
            ["message"] = "What is wrong with that field, in the request language. Show it under the input.",
        },
        [typeof(StorefrontProductView)] = new()
        {
            ["startingPrice"] = "\"Starts from\": the lowest price the Customer pays among this product's visible offers (after any active discount).",
            ["startingOriginalPrice"] = "Old price of the offer used for startingPrice, shown struck through. Null when that offer has no active discount.",
            ["startingDiscountPercent"] = "Discount percentage of the offer used for startingPrice, e.g. 20 for -20%. Null when there is no active discount.",
            ["brandId"] = "Null for unbranded products.",
            ["brandName"] = "Null for unbranded products.",
            ["variants"] = "Active variants that have at least one active Company offer."
        },
        [typeof(StorefrontVariantView)] = new()
        {
            ["options"] = "Dynamic attribute values of this variant, e.g. Color = Black.",
            ["offers"] = "One entry per Company selling this variant, cheapest first. The Customer picks one; send its companyId when adding to the cart."
        },
        [typeof(StorefrontOfferView)] = new()
        {
            ["price"] = "The price the Customer pays now (the discounted price during an active discount).",
            ["originalPrice"] = "Old price to show struck through. Null when there is no active discount.",
            ["discountPercent"] = "Whole-number discount percentage calculated by the system, e.g. 20. Null when there is no active discount.",
            ["discountEndsAt"] = "UTC end of the active discount, for a countdown. Null when there is no end date or no active discount.",
            ["stockQuantity"] = "Units this Company has available."
        },
        [typeof(CompanyOfferRequest)] = new()
        {
            ["price"] = "The Company's base selling price.",
            ["stockQuantity"] = "Units the Company has available.",
            ["isActive"] = "Inactive offers are hidden from Customers.",
            ["discountPrice"] = "Optional new price after the discount; must be greater than 0 and lower than price, max 2 decimals. The system calculates the percentage. Omit or send null to remove the discount.",
            ["discountStartsAt"] = "Optional ISO 8601 date-time with offset. Omitted: the discount starts immediately. Requires discountPrice.",
            ["discountEndsAt"] = "Optional ISO 8601 date-time with offset; must be in the future and after discountStartsAt. Omitted: the discount stays until removed."
        },
        [typeof(CompanyOfferView)] = new()
        {
            ["price"] = "The Company's base selling price.",
            ["discountPrice"] = "Saved discounted price, or null when there is no discount.",
            ["discountStartsAt"] = "UTC start of the discount, or null (starts immediately).",
            ["discountEndsAt"] = "UTC end of the discount, or null (until removed).",
            ["discountPercent"] = "Percentage calculated from price and discountPrice, even if the discount has not started yet. Null without a discount.",
            ["isDiscountActive"] = "True when the discount applies right now (within its dates).",
            ["effectivePrice"] = "The price Customers pay right now."
        },
        [typeof(CartItemView)] = new()
        {
            ["unitPrice"] = "Live price per unit, including an active Company discount. Not stored on the cart.",
            ["originalUnitPrice"] = "Old unit price to show struck through. Null when there is no active discount.",
            ["discountPercent"] = "Whole-number discount percentage, e.g. 20. Null when there is no active discount.",
            ["lineTotal"] = "unitPrice × quantity.",
            ["availableStock"] = "Units the Company has available now.",
            ["isAvailable"] = "False when the offer, Company, variant, product, category or brand is no longer active; the line is excluded from subtotal.",
            ["hasEnoughStock"] = "False when quantity is above availableStock."
        },
        [typeof(CartView)] = new()
        {
            ["id"] = "Null when the Customer has no cart yet.",
            ["subtotal"] = "Sum of lineTotal for available lines.",
            ["canCheckout"] = "True when the cart has lines and every line is available with enough stock."
        }
    };

    public Task TransformAsync(OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
    {
        if (Fields.TryGetValue(context.JsonTypeInfo.Type, out var fields) && schema.Properties is not null)
            foreach (var (name, description) in fields)
                if (schema.Properties.TryGetValue(name, out var property) && property is OpenApiSchema concrete)
                    concrete.Description ??= description;
        return Task.CompletedTask;
    }
}
