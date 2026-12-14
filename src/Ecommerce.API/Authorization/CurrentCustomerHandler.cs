using Ecommerce.Application.Identity;
using Microsoft.AspNetCore.Authorization;

namespace Ecommerce.API.Authorization;

public sealed class CurrentCustomerRequirement : IAuthorizationRequirement;

// Check current membership, not the potentially stale roles inside an access token.
public sealed class CurrentCustomerHandler(AccountService accounts)
    : AuthorizationHandler<CurrentCustomerRequirement>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, CurrentCustomerRequirement requirement)
    {
        if (await accounts.CurrentCustomerIdAsync(context.User) is not null)
            context.Succeed(requirement);
    }
}
