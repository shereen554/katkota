using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using Ecommerce.API.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace Ecommerce.API.Documentation;

public sealed class ApiOperationTransformer : IOpenApiOperationTransformer
{
    public async Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        var metadata = context.Description.ActionDescriptor.EndpointMetadata;
        var authorization = metadata.OfType<IAuthorizeData>().ToArray();
        var secured = authorization.Length > 0 && !metadata.OfType<IAllowAnonymous>().Any();
        if (secured)
        {
            operation.Security = [new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("Bearer", context.Document)] = []
            }];
            operation.Description += authorization.Any(a => a.Policy == "CurrentAdmin")
                ? "\n\n**Authorization:** Requires an active, unlocked Admin. Current role membership is checked in the database on each request."
                : authorization.Any(a => a.Policy == "CurrentCompany")
                    ? "\n\n**Authorization:** Requires the account of this Company (companyId in the path) or an Admin. Other Companies and Customers get 403."
                    : "\n\n**Authorization:** Requires a valid access token for a signed-in user.";
            operation.Responses ??= new();
            operation.Responses.TryAdd("401", new OpenApiResponse { Description = "Unauthorized: missing or invalid access token. The response may have no body." });
            if (authorization.Any(a => a.Policy == "CurrentAdmin"))
                operation.Responses.TryAdd("403", new OpenApiResponse { Description = "Forbidden: the user does not currently have Admin access. The response may have no body." });
        }
        else operation.Description += "\n\n**Authorization:** No access token required.";

        operation.Parameters ??= [];
        operation.Parameters.Add(new OpenApiParameter
        {
            Name = "Accept-Language", In = ParameterLocation.Header, Required = false,
            Description = "Language for API business and validation messages: ar or en. Catalog content is not translated; some framework and system messages are fixed.",
            Schema = new OpenApiSchema
            {
                Type = JsonSchemaType.String,
                Enum = [JsonValue.Create("ar")!, JsonValue.Create("en")!], Default = JsonValue.Create("ar")
            }
        });
        foreach (var parameter in operation.Parameters.Where(p => p.In is ParameterLocation.Path or ParameterLocation.Query))
        {
            var integerId = parameter.Name is "companyId" or "brandId" or "categoryId" or "productId";
            if (integerId && parameter.Schema is OpenApiSchema integer)
            {
                integer.Type = JsonSchemaType.Integer;
                integer.Pattern = null;
            }
            parameter.Description = parameter.In == ParameterLocation.Path
                ? $"{parameter.Name}: the record's {(integerId ? "integer ID" : "GUID")}."
                : StorefrontQuery(context.Description.RelativePath, parameter.Name)
                  ?? $"{parameter.Name}: optional {(integerId ? "integer ID" : "GUID")} filter. Omit to list all records. An empty list returns [] with HTTP 200.";
        }
        if (operation.Responses is not null)
        {
            foreach (var pair in operation.Responses)
                pair.Value.Description = pair.Key switch
                {
                    "200" => "Success. See Example Value and Schema for the response shape.",
                    "201" => "Created. The response includes the new record ID and fields.",
                    "204" => "Success with no response body; do not call response.json().",
                    "400" => "Invalid input. Body: ApiErrorResponse. code validation_failed lists each invalid field in errors[] (field = JSON name, message to show next to it); other codes are business rules (see operation details).",
                    "401" => "Not signed in or the token expired: code unauthorized. Refresh the token or sign in again.",
                    "403" => "Signed in but not allowed: code forbidden.",
                    "404" => "The record is missing, deleted or not yours. Body: ApiErrorResponse with a specific code.",
                    "409" => "Conflict: duplicate value, business rule, or concurrent_update (someone changed it at the same time: reload and retry).",
                    "429" => "Too many requests: wait retryAfterSeconds (also in the Retry-After header).",
                    "500" => "Server error (code server_error); do not assume the operation succeeded. Send traceId to support.",
                    "503" => "Database connection unavailable.",
                    _ => pair.Value.Description
                };
        }
        if (operation.Responses?.TryGetValue("400", out var badRequest) == true)
        {
            var error = await context.GetOrCreateSchemaAsync(typeof(ApiErrorResponse), null, cancellationToken);
            operation.Responses["400"] = new OpenApiResponse
            {
                Description = badRequest.Description,
                Content = new Dictionary<string, OpenApiMediaType> { ["application/json"] = new() { Schema = error } }
            };
        }
        var route = context.Description.RelativePath ?? "";
        var example = route switch
        {
            "api/auth/register" => """{"fullName":"Alex Customer","email":"customer@example.com","password":"ExamplePass123","confirmPassword":"ExamplePass123"}""",
            "api/auth/login" => """{"email":"customer@example.com","password":"ExamplePass123"}""",
            "api/auth/refresh" => """{"refreshToken":"paste-refresh-token-here"}""",
            _ when route == "api/attributes" && context.Description.HttpMethod == "POST" => """{"name":"Color","displayName":"Color","isActive":true}""",
            _ when route.StartsWith("api/attributes/") && route.EndsWith("/values") => """{"value":"Red","sortOrder":0}""",
            _ when route.StartsWith("api/attributes/") && route.Contains("/values/") => """{"value":"Blue","sortOrder":1}""",
            _ when route.StartsWith("api/attributes/") => """{"name":"Color","displayName":"Color","isActive":true}""",
            _ when route.StartsWith("api/products/") && route.Contains("/variants") => """{"sku":"PHONE-BLACK-128","barcode":null,"isActive":true,"attributeValueIds":[]}""",
            _ when route.StartsWith("api/companies/") && route.Contains("/offers") => """{"price":100,"stockQuantity":10,"isActive":true,"discountPrice":80,"discountStartsAt":null,"discountEndsAt":"2026-12-31T23:59:59+02:00"}""",
            _ when route.StartsWith("api/companies") => """{"name":"Example Company","logoUrl":"https://example.com/company.png","description":"Company description","website":"https://example.com","isActive":true}""",
            _ when route.StartsWith("api/brands") => """{"name":"Example Brand","companyId":1,"logoUrl":"https://example.com/logo.png","description":"Brand description","isActive":true}""",
            _ when route.StartsWith("api/categories") => """{"name":"Electronics","slug":"electronics","description":"Devices and accessories","imageUrl":"https://example.com/category.png","parentCategoryId":null,"isActive":true}""",
            _ when route.StartsWith("api/products") => """{"name":"New Phone","slug":"new-phone","shortDescription":"Smartphone","description":"Product details","categoryId":1,"brandId":1,"isActive":true,"isFeatured":false}""",
            _ when route.StartsWith("api/roles") => """{"name":"Support"}""",
            _ => null
        };
        if (example is not null && operation.RequestBody?.Content is not null)
        {
            operation.RequestBody.Description = "JSON body. IDs in examples are placeholders; replace them with existing IDs. For PUT, include every field whose value should be retained.";
            foreach (var media in operation.RequestBody.Content.Values)
                media.Example = JsonNode.Parse(example);
        }
    }

    private static string? StorefrontQuery(string? route, string? name) => route != "api/storefront/products" ? null : name switch
    {
        "companyId" => "Optional. Only products sold (active offer) by this Company. Combine freely with the other filters.",
        "brandId" => "Optional. Only products of this Brand.",
        "categoryId" => "Optional. Products in this Category and every Category below it.",
        "page" => "Page number, starting at 1. Default 1.",
        "pageSize" => "Items per page, 1-100. Default 20.",
        _ => null
    };
}
