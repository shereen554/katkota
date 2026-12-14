using Ecommerce.Application.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace Ecommerce.API.Controllers;

public abstract class ApplicationControllerBase(IStringLocalizer<SharedResource> text) : ControllerBase
{
    protected IStringLocalizer<SharedResource> Text { get; } = text;

    /// <summary>Every failure uses the shared error shape: {code, message, traceId, errors}.</summary>
    protected IActionResult FailureResponse(Failure failure) =>
        Errors.ApiErrors.Result(HttpContext, failure.Kind switch
        {
            FailureKind.Invalid => 400,
            FailureKind.NotFound => 404,
            FailureKind.Conflict => 409,
            _ => 500
        }, failure.Code, failure.MessageKey,
        failure.DetailKeys?.Select(key => new Contracts.ApiFieldError(null, Text[key].Value)).ToArray());
}
