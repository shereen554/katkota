using Ecommerce.API.Contracts;
using Ecommerce.Application.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Ecommerce.API.Controllers;

[ApiController]
[Route("api/admin/users")]
[Authorize(Policy = "CurrentAdmin")]
public sealed class AdminUsersController(UsersService users) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Admin: list users")]
    [EndpointDescription("All users, newest first, with their roles and Companies. search (up to 100 characters) matches part of the name or email; role filters by a role name such as Admin, Company or Customer. Paginated with page (from 1) and pageSize (1-100, default 20); the X-Total-Count header has the number of matching users. isLockedOut: blocked for a while after too many wrong passwords. Bad paging returns 400 invalid_pagination; a longer search returns 400 invalid_search.")]
    [ProducesResponseType(typeof(UserListItem[]), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    public async Task<IActionResult> List([FromQuery] string? search = null, [FromQuery] string? role = null,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        if (page < 1 || pageSize is < 1 or > 100 || (long)(page - 1) * pageSize > int.MaxValue)
            return Errors.ApiErrors.Result(HttpContext, 400, "invalid_pagination", "InvalidPagination");
        if (search is { Length: > UsersService.MaxSearchLength })
            return Errors.ApiErrors.Result(HttpContext, 400, "invalid_search", "InvalidSearch");
        var result = await users.ListAsync(search, role, page, pageSize, ct);
        Response.Headers["X-Total-Count"] = result.Total.ToString();
        return Ok(result.Items);
    }

    [HttpGet("{userId:guid}")]
    [EndpointSummary("Admin: get a user")]
    [EndpointDescription("One user with roles and Companies. Unknown ids return 404 user_not_found.")]
    [ProducesResponseType(typeof(UserListItem), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 404)]
    public async Task<IActionResult> Get(Guid userId, CancellationToken ct) =>
        await users.GetAsync(userId, ct) is { } user ? Ok(user)
            : Errors.ApiErrors.Result(HttpContext, 404, "user_not_found", "UserNotFound");
}
