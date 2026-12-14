namespace Ecommerce.API.Logging;

public sealed class RequestFailureLoggingMiddleware(RequestDelegate next, ILogger<RequestFailureLoggingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var traceId = context.TraceIdentifier;
        context.Response.OnStarting(() =>
        {
            context.Response.Headers["X-Trace-Id"] = traceId;
            return Task.CompletedTask;
        });

        try
        {
            await next(context);
            if (context.Response.StatusCode >= 400)
            {
                if (context.Response.StatusCode >= 500)
                    logger.LogCritical(
                        "HTTP failure: status={StatusCode} method={Method} path={Path} traceId={TraceId} reason={Reason}",
                        context.Response.StatusCode, context.Request.Method, context.Request.Path,
                        traceId, GetSafeReason(context));
                else
                    logger.LogWarning(
                        "HTTP failure: status={StatusCode} method={Method} path={Path} traceId={TraceId} reason={Reason}",
                        context.Response.StatusCode, context.Request.Method, context.Request.Path,
                        traceId, GetSafeReason(context));
            }
        }
        catch (Exception exception)
        {
            logger.LogCritical(exception, "Unhandled request error: method={Method} path={Path} traceId={TraceId}",
                context.Request.Method, context.Request.Path, traceId);
            throw;
        }
    }

    private static string GetSafeReason(HttpContext context)
    {
        if (context.Response.StatusCode != StatusCodes.Status401Unauthorized)
            return context.Response.StatusCode == StatusCodes.Status403Forbidden ? "access_denied" : "see_response";

        if (context.Request.Path.Equals("/api/auth/login", StringComparison.OrdinalIgnoreCase))
            return "invalid_credentials_or_ineligible_account";

        var authorization = context.Request.Headers.Authorization.ToString();
        if (string.IsNullOrWhiteSpace(authorization)) return "missing_authorization_header";
        if (authorization.StartsWith("Bearer Bearer ", StringComparison.OrdinalIgnoreCase))
            return "duplicate_bearer_prefix";
        if (authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return "invalid_or_expired_access_token";
        return "unsupported_authorization_scheme";
    }
}
