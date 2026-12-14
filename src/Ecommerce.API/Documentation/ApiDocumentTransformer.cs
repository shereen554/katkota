using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Ecommerce.API.Documentation;

public sealed class ApiDocumentTransformer : IOpenApiDocumentTransformer
{
    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        document.Info.Title = "Ecommerce API — Frontend Reference";
        document.Info.Description = "Documentation for the currently implemented APIs. Expand an operation for its purpose, request fields, examples, and responses. " +
            "Log in first, then paste only the JWT accessToken into Authorize (without the Bearer prefix). " +
            "Catalog and role management, including GET operations, require Admin access. " +
            "Accept-Language can be ar (default) or en for API validation/business messages; this documentation is in English. " +
            "PUT replaces all editable fields. HTTP 204 has no response body. Lists are arrays without pagination. " +
            "Attribute and variant management are available to Admins. The public customer catalog (with Company/Brand/Category filters and Company discounts), cart and addresses are available. Image upload, checkout and orders are not yet implemented.";
        document.Components ??= new();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT",
            Description = "Paste only the accessToken returned by login, without the Bearer prefix. Do not use refreshToken here."
        };
        foreach (var (schemaName, fields) in new Dictionary<string, string[]>
        {
            ["CompanyResponse"] = ["id"],
            ["BrandRequest"] = ["companyId"],
            ["BrandResponse"] = ["id", "companyId"],
            ["CategoryRequest"] = ["parentCategoryId"],
            ["CategoryResponse"] = ["id", "parentCategoryId"],
            ["ProductRequest"] = ["brandId", "categoryId"],
            ["ProductResponse"] = ["id", "brandId", "categoryId"]
        })
        {
            if (document.Components.Schemas?.TryGetValue(schemaName, out var schema) != true || schema is not OpenApiSchema concrete)
                continue;
            foreach (var field in fields)
                if (concrete.Properties?.TryGetValue(field, out var property) == true && property is OpenApiSchema integer)
                {
                    integer.Type = JsonSchemaType.Integer | (field == "parentCategoryId" ? JsonSchemaType.Null : 0);
                    integer.Pattern = null;
                }
        }
        return Task.CompletedTask;
    }
}
