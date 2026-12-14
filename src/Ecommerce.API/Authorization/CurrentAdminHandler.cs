using Ecommerce.Application.Identity;
using Microsoft.AspNetCore.Authorization;

namespace Ecommerce.API.Authorization;

public class CurrentAdminRequirement : IAuthorizationRequirement;

// Check current membership, not the potentially stale roles inside an access token.
public class CurrentAdminHandler(AccountService accounts)
    : AuthorizationHandler<CurrentAdminRequirement>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, CurrentAdminRequirement requirement)
    {
        if (await accounts.IsCurrentAdminAsync(context.User))
            context.Succeed(requirement);
    }
}
