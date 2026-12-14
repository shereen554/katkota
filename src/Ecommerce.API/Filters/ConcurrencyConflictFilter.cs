using Ecommerce.Application.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Localization;

namespace Ecommerce.API.Filters;

/// <summary>Turns an optimistic concurrency conflict into 409 {code: concurrent_update} instead of a 500.</summary>
public sealed class ConcurrencyConflictFilter : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        if (context.Exception is not ConcurrencyConflictException) return;
        context.Result = Errors.ApiErrors.Result(context.HttpContext, StatusCodes.Status409Conflict, "concurrent_update", "ConcurrentUpdate");
        context.ExceptionHandled = true;
    }
}
