using Ecommerce.Application.Identity;
using Ecommerce.API.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace Ecommerce.API.Controllers;

[ApiController]
[Route("api/companies/{companyId:int}/users")]
[Authorize(Policy = "CurrentAdmin")]
public sealed class CompanyUsersController(CompanyMembershipService members, IStringLocalizer<SharedResource> text)
    : ApplicationControllerBase(text)
{
    [HttpPost]
    public async Task<IActionResult> Create(int companyId, CompanyAccountRequest request, CancellationToken ct)
    {
        var result = await members.CreateAccountAsync(companyId, request.FullName,
            request.Email, request.Password, ct);
        return result.Error is { } error ? FailureResponse(error) : StatusCode(201, result.Value);
    }

    [HttpGet]
    public async Task<IActionResult> List(int companyId, CancellationToken ct)
    {
        var result = await members.ListAsync(companyId, ct);
        return result.Error is { } error ? FailureResponse(error) : Ok(result.Value);
    }

    [HttpPut("{userId:guid}")]
    public async Task<IActionResult> Link(int companyId, Guid userId, CancellationToken ct)
    {
        var result = await members.LinkAsync(companyId, userId, ct);
        return result.Error is { } error ? FailureResponse(error) : NoContent();
    }

    [HttpDelete("{userId:guid}")]
    public async Task<IActionResult> Unlink(int companyId, Guid userId, CancellationToken ct)
    {
        var result = await members.UnlinkAsync(companyId, userId, ct);
        return result.Error is { } error ? FailureResponse(error) : NoContent();
    }
}
