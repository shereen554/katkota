using Ecommerce.Application.Identity;
using Microsoft.AspNetCore.Authorization;

namespace Ecommerce.API.Authorization;

public sealed class CurrentCompanyRequirement : IAuthorizationRequirement;

public sealed class CurrentCompanyHandler(AccountService accounts, IHttpContextAccessor http)
    : AuthorizationHandler<CurrentCompanyRequirement>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, CurrentCompanyRequirement requirement)
    {
        var raw = http.HttpContext?.Request.RouteValues["companyId"]?.ToString();
        if (int.TryParse(raw, out var companyId) && await accounts.CanManageCompanyAsync(context.User, companyId))
            context.Succeed(requirement);
    }
}
