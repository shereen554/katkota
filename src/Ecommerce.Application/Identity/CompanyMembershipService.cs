using Ecommerce.Application.Catalog;
using Ecommerce.Application.Common;

namespace Ecommerce.Application.Identity;

public sealed class CompanyMembershipService(IIdentityStore identity, ICatalogStore catalog)
{
    public async Task<Outcome<AccountDetails>> CreateAccountAsync(int companyId, string fullName,
        string email, string password, CancellationToken ct)
    {
        await using var tx = await identity.BeginSerializableAsync(ct);
        if (await catalog.FindCompanyAsync(companyId, false, ct) is null)
            return Outcome<AccountDetails>.Fail(FailureKind.NotFound, "company_not_found", "CompanyNotFound");
        var id = Guid.NewGuid();
        var name = fullName.Trim();
        var address = email.Trim();
        if (await identity.CreateUserAsync(id, name, address, password) != IdentityWriteResult.Success)
            return Outcome<AccountDetails>.Fail(FailureKind.Invalid, "registration_failed", "RegisterFailed");
        if (await identity.AddUserToRoleAsync(id, "Company") != IdentityWriteResult.Success)
            return Outcome<AccountDetails>.Fail(FailureKind.Unexpected, "registration_failed", "TryLater");
        await identity.AddCompanyUserAsync(companyId, id);
        await tx.CommitAsync(ct);
        return Outcome<AccountDetails>.Success(new(id, name, address, ["Company"]));
    }

    public async Task<Outcome<IReadOnlyList<Guid>>> ListAsync(int companyId, CancellationToken ct)
    {
        if (await catalog.FindCompanyAsync(companyId, false, ct) is null)
            return Outcome<IReadOnlyList<Guid>>.Fail(FailureKind.NotFound, "company_not_found", "CompanyNotFound");
        return Outcome<IReadOnlyList<Guid>>.Success(await identity.ListCompanyUserIdsAsync(companyId));
    }

    public async Task<Outcome<bool>> LinkAsync(int companyId, Guid userId, CancellationToken ct)
    {
        await using var tx = await identity.BeginSerializableAsync(ct);
        if (await catalog.FindCompanyAsync(companyId, false, ct) is null)
            return Outcome<bool>.Fail(FailureKind.NotFound, "company_not_found", "CompanyNotFound");
        if (await identity.FindUserByIdAsync(userId) is not { IsActive: true })
            return Outcome<bool>.Fail(FailureKind.Invalid, "invalid_company_user", "CompanyUserInvalid");
        if (!await identity.IsInRoleAsync(userId, "Company") &&
            await identity.AddUserToRoleAsync(userId, "Company") != IdentityWriteResult.Success)
            return Outcome<bool>.Fail(FailureKind.Invalid, "invalid_company_user", "CompanyUserInvalid");
        if (!await identity.CompanyUserExistsAsync(companyId, userId))
            await identity.AddCompanyUserAsync(companyId, userId);
        await tx.CommitAsync(ct);
        return Outcome<bool>.Success(true);
    }

    public async Task<Outcome<bool>> UnlinkAsync(int companyId, Guid userId, CancellationToken ct)
    {
        await using var tx = await identity.BeginSerializableAsync(ct);
        if (!await identity.CompanyUserExistsAsync(companyId, userId))
            return Outcome<bool>.Fail(FailureKind.NotFound, "company_user_not_found", "CompanyUserNotFound");
        await identity.RemoveCompanyUserAsync(companyId, userId);
        await tx.CommitAsync(ct);
        return Outcome<bool>.Success(true);
    }
}
