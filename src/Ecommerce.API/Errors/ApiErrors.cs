using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Ecommerce.API.Contracts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;

namespace Ecommerce.API.Contracts
{
    /// <summary>One invalid field. field is the JSON name in the request (camelCase, e.g. "items[0].quantity").</summary>
    public sealed record ApiFieldError(string? Field, string Message);

    /// <summary>
    /// The one error shape for every 4xx/5xx response:
    /// code (stable, for code checks), message (in the Accept-Language language, for display), traceId (for support),
    /// errors (per-field problems; empty when the error is not about one field), retryAfterSeconds (only with 429).
    /// </summary>
    public sealed record ApiErrorResponse(string Code, string Message, string TraceId, IReadOnlyList<ApiFieldError> Errors,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] int? RetryAfterSeconds = null);
}

namespace Ecommerce.API.Errors
{
    public static class ApiErrors
    {
        public static ApiErrorResponse Create(HttpContext http, string code, string messageKey,
            IReadOnlyList<ApiFieldError>? errors = null, int? retryAfterSeconds = null, params object[] args)
        {
            var text = http.RequestServices.GetRequiredService<IStringLocalizer<SharedResource>>();
            return new(code, text[messageKey, args].Value, http.TraceIdentifier, errors ?? [], retryAfterSeconds);
        }

        public static ObjectResult Result(HttpContext http, int status, string code, string messageKey,
            IReadOnlyList<ApiFieldError>? errors = null, int? retryAfterSeconds = null, params object[] args)
        {
            if (retryAfterSeconds is { } retry) http.Response.Headers.RetryAfter = retry.ToString();
            return new ObjectResult(Create(http, code, messageKey, errors, retryAfterSeconds, args)) { StatusCode = status };
        }

        public static Task WriteAsync(HttpContext http, int status, string code, string messageKey,
            int? retryAfterSeconds = null, params object[] args)
        {
            http.Response.StatusCode = status;
            if (retryAfterSeconds is { } retry) http.Response.Headers.RetryAfter = retry.ToString();
            return http.Response.WriteAsJsonAsync(Create(http, code, messageKey, null, retryAfterSeconds, args));
        }

        /// <summary>Same error shape for responses that have no body: 401, 403, unknown routes, wrong method or content type.</summary>
        public static Task StatusCodePageAsync(HttpContext http) => http.Response.StatusCode switch
        {
            401 => WriteAsync(http, 401, "unauthorized", "Unauthorized"),
            403 => WriteAsync(http, 403, "forbidden", "Forbidden"),
            404 => WriteAsync(http, 404, "not_found", "NotFound"),
            405 => WriteAsync(http, 405, "method_not_allowed", "MethodNotAllowed"),
            415 => WriteAsync(http, 415, "unsupported_media_type", "UnsupportedMediaType"),
            var other => WriteAsync(http, other, other >= 500 ? "server_error" : "request_failed", other >= 500 ? "ServerError" : "RequestFailed")
        };

        /// <summary>Unhandled exceptions: no details leak; the traceId links the response to the error log.</summary>
        public static Task ServerErrorAsync(HttpContext http) => WriteAsync(http, 500, "server_error", "ServerError");
    }

    /// <summary>
    /// Turns model validation (DataAnnotations, wrong JSON types, unknown enum names, bad query values) into
    /// 400 {code: "validation_failed", errors: [{field, message}]} with camelCase field names and localized messages.
    /// </summary>
    public static partial class ValidationErrors
    {
        public static IActionResult Response(ActionContext context)
        {
            var http = context.HttpContext;
            var text = http.RequestServices.GetRequiredService<IStringLocalizer<SharedResource>>();
            var parameters = context.ActionDescriptor.Parameters.ToDictionary(p => p.Name, StringComparer.OrdinalIgnoreCase);
            var errors = new List<ApiFieldError>();
            // When the JSON itself is wrong, MVC also reports the body parameter as missing; show only the JSON problem.
            var hasJsonError = context.ModelState.Keys.Any(k => k.StartsWith('$'));
            foreach (var (key, entry) in context.ModelState)
            {
                if (hasJsonError && !key.StartsWith('$') && parameters.TryGetValue(key, out var bp)
                    && bp.BindingInfo?.BindingSource == BindingSource.Body) continue;
                foreach (var error in entry.Errors)
                    errors.Add(Describe(key, error, parameters, text));
            }

            var distinct = errors.DistinctBy(e => (e.Field, e.Message)).ToArray();
            var body = distinct.All(e => e.Field is null) && distinct.Length == 1
                ? ApiErrors.Create(http, "invalid_request", "InvalidRequest", distinct)
                : ApiErrors.Create(http, "validation_failed", "ValidationFailed", distinct);
            return new BadRequestObjectResult(body);
        }

        private static ApiFieldError Describe(string key, ModelError error,
            IReadOnlyDictionary<string, ParameterDescriptor> parameters, IStringLocalizer text)
        {
            // Keys starting with "$" come from the JSON reader (wrong JSON, wrong type, unknown enum name).
            var fromJson = key.StartsWith('$') || error.Exception is not null;
            var path = key.StartsWith('$') ? key.TrimStart('$').TrimStart('.') : key;
            // A missing or empty body is reported against the action parameter name (e.g. "request").
            if (!fromJson && ((parameters.TryGetValue(path, out var bodyParameter) && bodyParameter.BindingInfo?.BindingSource == BindingSource.Body)
                || path.Length == 0))
                return new(null, text["RequestBodyRequired"].Value);

            var field = path.Length == 0 ? null : CamelCase(path);
            if (fromJson)
            {
                if (path.Length == 0) return new(null, text["InvalidJson"].Value);
                var enumType = EnumTypeFromJsonError(error.Exception?.Message ?? error.ErrorMessage);
                return enumType is null
                    ? new(field, text["InvalidFieldFormat"].Value)
                    : new(field, text["InvalidEnumValue", string.Join(", ", Enum.GetNames(enumType))].Value);
            }

            // Query/route values that cannot be converted, e.g. ?status=Shipped2.
            if (parameters.TryGetValue(path, out var p) && (Nullable.GetUnderlyingType(p.ParameterType) ?? p.ParameterType) is { IsEnum: true } enumParameter)
                return new(field, text["InvalidEnumValue", string.Join(", ", Enum.GetNames(enumParameter))].Value);

            return new(field, string.IsNullOrWhiteSpace(error.ErrorMessage) ? text["InvalidFieldFormat"].Value : error.ErrorMessage);
        }


        private static Type? EnumTypeFromJsonError(string message)
        {
            var match = ConvertedTo().Match(message);
            if (!match.Success) return null;
            var name = match.Groups[1].Value;
            var nullable = NullableOf().Match(name);
            if (nullable.Success) name = nullable.Groups[1].Value;
            var type = AppDomain.CurrentDomain.GetAssemblies()
                .Where(a => a.GetName().Name?.StartsWith("Ecommerce.") == true)
                .Select(a => a.GetType(name)).FirstOrDefault(t => t is not null);
            return type is { IsEnum: true } ? type : null;
        }

        /// <summary>"Items[0].Quantity" → "items[0].quantity", "$.discountPrice" → "discountPrice".</summary>
        private static string CamelCase(string path) => string.Join('.', path.Split('.').Select(segment =>
            segment.Length == 0 ? segment : char.ToLowerInvariant(segment[0]) + segment[1..]));

        [GeneratedRegex(@"converted to ([\w\.\`\[\], =]+?)\. Path", RegexOptions.CultureInvariant)]
        private static partial Regex ConvertedTo();

        [GeneratedRegex(@"System\.Nullable`1\[\[?([\w\.]+)", RegexOptions.CultureInvariant)]
        private static partial Regex NullableOf();
    }

    /// <summary>Localized messages for values MVC cannot bind (query strings, route values, form fields).</summary>
    public sealed class LocalizedBindingMessages(IStringLocalizerFactory factory) : IConfigureOptions<Microsoft.AspNetCore.Mvc.MvcOptions>
    {
        public void Configure(Microsoft.AspNetCore.Mvc.MvcOptions options)
        {
            var text = factory.Create(typeof(SharedResource));
            var m = options.ModelBindingMessageProvider;
            m.SetAttemptedValueIsInvalidAccessor((value, _) => text["InvalidFieldValue", value].Value);
            m.SetValueIsInvalidAccessor(value => text["InvalidFieldValue", value].Value);
            m.SetValueMustBeANumberAccessor(_ => text["FieldMustBeNumber"].Value);
            m.SetMissingBindRequiredValueAccessor(_ => text["FieldRequired"].Value);
            m.SetMissingKeyOrValueAccessor(() => text["FieldRequired"].Value);
            m.SetValueMustNotBeNullAccessor(_ => text["FieldRequired"].Value);
            m.SetMissingRequestBodyRequiredValueAccessor(() => text["RequestBodyRequired"].Value);
            m.SetNonPropertyAttemptedValueIsInvalidAccessor(value => text["InvalidFieldValue", value].Value);
            m.SetUnknownValueIsInvalidAccessor(_ => text["InvalidFieldFormat"].Value);
            m.SetNonPropertyUnknownValueIsInvalidAccessor(() => text["InvalidFieldFormat"].Value);
            m.SetNonPropertyValueMustBeANumberAccessor(() => text["FieldMustBeNumber"].Value);
        }
    }
}
