using Ecommerce.API.Contracts;
using Ecommerce.Application.Common;
using Ecommerce.Application.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace Ecommerce.API.Controllers;

[ApiController]
[Route("api/roles")]
[Authorize(Policy = "CurrentAdmin")]
public sealed class RolesController(RoleService roles, IStringLocalizer<SharedResource> text) : ApplicationControllerBase(text)
{
    [EndpointSummary("List roles")]
    [EndpointDescription("Return all roles sorted by name for Admin role management. Each item has id and name.")]
    [ProducesResponseType(typeof(RoleResponse[]), 200)]
    [HttpGet]
    public async Task<IActionResult> List() => Ok((await roles.ListAsync()).Select(MapRole).ToArray());

    [EndpointSummary("Get a role")]
    [EndpointDescription("Return a role's id and name. Missing roles return 404 role_not_found.")]
    [ProducesResponseType(typeof(RoleResponse), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 404)]
    [HttpGet("{roleId:guid}")]
    public async Task<IActionResult> Get(Guid roleId)
    {
        var role = await roles.GetAsync(roleId);
        return role is null ? FailureResponse(new(FailureKind.NotFound, "role_not_found", "RoleNotFound")) : Ok(MapRole(role));
    }

    [EndpointSummary("Create a role")]
    [EndpointDescription("Create a custom role using a unique name (up to 256 characters). Returns 201 with a Location header; duplicate names return 409.")]
    [ProducesResponseType(typeof(RoleResponse), 201)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    [ProducesResponseType(typeof(ApiErrorResponse), 409)]
    [HttpPost]
    public async Task<IActionResult> Create(RoleRequest request)
    {
        var result = await roles.CreateAsync(request.Name);
        return result.Error is { } error ? FailureResponse(error)
            : CreatedAtAction(nameof(Get), new { roleId = result.Value!.Id }, MapRole(result.Value));
    }

    [EndpointSummary("Rename a role")]
    [EndpointDescription("Rename a custom role by ID. Built-in Admin and Customer roles cannot be renamed; duplicate names return 409.")]
    [ProducesResponseType(typeof(RoleResponse), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    [ProducesResponseType(typeof(ApiErrorResponse), 404)]
    [ProducesResponseType(typeof(ApiErrorResponse), 409)]
    [HttpPut("{roleId:guid}")]
    public async Task<IActionResult> Update(Guid roleId, RoleRequest request)
    {
        var result = await roles.UpdateAsync(roleId, request.Name);
        return result.Error is { } error ? FailureResponse(error) : Ok(MapRole(result.Value!));
    }

    [EndpointSummary("Delete a role")]
    [EndpointDescription("Delete an unassigned custom role. Built-in Admin and Customer roles are protected; assigned roles return 409 role_in_use.")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    [ProducesResponseType(typeof(ApiErrorResponse), 404)]
    [ProducesResponseType(typeof(ApiErrorResponse), 409)]
    [HttpDelete("{roleId:guid}")]
    public async Task<IActionResult> Delete(Guid roleId, CancellationToken ct)
    {
        var result = await roles.DeleteAsync(roleId, ct);
        return result.Error is { } error ? FailureResponse(error) : NoContent();
    }

    [EndpointSummary("List a user's roles")]
    [EndpointDescription("Return roles assigned to the user identified by userId. Missing users return 404 user_not_found.")]
    [ProducesResponseType(typeof(RoleResponse[]), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 404)]
    [HttpGet("/api/users/{userId:guid}/roles")]
    public async Task<IActionResult> UserRoles(Guid userId)
    {
        var result = await roles.UserRolesAsync(userId);
        return result.Error is { } error ? FailureResponse(error) : Ok(result.Value!.Select(MapRole).ToArray());
    }

    [EndpointSummary("Assign a role to a user")]
    [EndpointDescription("Add the specified role without removing existing roles. This PUT is idempotent and returns 204. Missing user or role returns 404.")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    [ProducesResponseType(typeof(ApiErrorResponse), 404)]
    [HttpPut("/api/users/{userId:guid}/roles/{roleId:guid}")]
    public async Task<IActionResult> Assign(Guid userId, Guid roleId, CancellationToken ct)
    {
        var result = await roles.AssignAsync(userId, roleId, ct);
        return result.Error is { } error ? FailureResponse(error) : NoContent();
    }

    [EndpointSummary("Remove a role from a user")]
    [EndpointDescription("Remove one role assignment without changing other roles. This DELETE is idempotent. Removing the last active Admin returns 409.")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    [ProducesResponseType(typeof(ApiErrorResponse), 404)]
    [ProducesResponseType(typeof(ApiErrorResponse), 409)]
    [HttpDelete("/api/users/{userId:guid}/roles/{roleId:guid}")]
    public async Task<IActionResult> Unassign(Guid userId, Guid roleId, CancellationToken ct)
    {
        var result = await roles.UnassignAsync(userId, roleId, ct);
        return result.Error is { } error ? FailureResponse(error) : NoContent();
    }

    private static RoleResponse MapRole(RoleView role) => new(role.Id, role.Name);
}
