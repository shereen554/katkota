using Ecommerce.Application.Common;

namespace Ecommerce.Application.Identity;

public sealed class RoleService(IIdentityStore store)
{
    public Task<IReadOnlyList<RoleView>> ListAsync() => store.ListRolesAsync();
    public Task<RoleView?> GetAsync(Guid id) => store.FindRoleAsync(id);

    public async Task<Outcome<RoleView>> CreateAsync(string name)
    {
        var id = Guid.NewGuid();
        var cleanName = name.Trim();
        var result = await store.CreateRoleAsync(id, cleanName);
        if (result != IdentityWriteResult.Success)
            return FailWrite<RoleView>(result);
        return Outcome<RoleView>.Success((await store.FindRoleAsync(id))!);
    }

    public async Task<Outcome<RoleView>> UpdateAsync(Guid id, string name)
    {
        var role = await store.FindRoleAsync(id);
        if (role is null) return Outcome<RoleView>.Fail(FailureKind.NotFound, "role_not_found", "RoleNotFound");
        if (IsSystemRole(role)) return Outcome<RoleView>.Fail(FailureKind.Conflict, "system_role", "SystemRoleProtected");
        var result = await store.RenameRoleAsync(id, name.Trim());
        if (result != IdentityWriteResult.Success) return FailWrite<RoleView>(result);
        return Outcome<RoleView>.Success((await store.FindRoleAsync(id))!);
    }

    public async Task<Outcome<bool>> DeleteAsync(Guid id, CancellationToken ct)
    {
        await using var tx = await store.BeginSerializableAsync(ct);
        var role = await store.FindRoleAsync(id);
        if (role is null) return Outcome<bool>.Fail(FailureKind.NotFound, "role_not_found", "RoleNotFound");
        if (IsSystemRole(role)) return Outcome<bool>.Fail(FailureKind.Conflict, "system_role", "SystemRoleProtected");
        if (await store.RoleHasMembersAsync(id))
            return Outcome<bool>.Fail(FailureKind.Conflict, "role_in_use", "RoleInUse");
        var result = await store.DeleteRoleAsync(id);
        if (result != IdentityWriteResult.Success) return FailWrite<bool>(result);
        await tx.CommitAsync(ct);
        return Outcome<bool>.Success(true);
    }

    public async Task<Outcome<IReadOnlyList<RoleView>>> UserRolesAsync(Guid userId)
    {
        if (await store.FindUserByIdAsync(userId) is null)
            return Outcome<IReadOnlyList<RoleView>>.Fail(FailureKind.NotFound, "user_not_found", "UserNotFound");
        return Outcome<IReadOnlyList<RoleView>>.Success(await store.ListUserRolesAsync(userId));
    }

    public async Task<Outcome<bool>> AssignAsync(Guid userId, Guid roleId, CancellationToken ct)
    {
        await using var tx = await store.BeginSerializableAsync(ct);
        if (await store.FindUserByIdAsync(userId) is null)
            return Outcome<bool>.Fail(FailureKind.NotFound, "user_not_found", "UserNotFound");
        var role = await store.FindRoleAsync(roleId);
        if (role is null) return Outcome<bool>.Fail(FailureKind.NotFound, "role_not_found", "RoleNotFound");
        if (!await store.IsInRoleAsync(userId, role.Name) &&
            await store.AddUserToRoleAsync(userId, role.Name) != IdentityWriteResult.Success)
            return Outcome<bool>.Fail(FailureKind.Invalid, "role_operation_failed", "RoleOperationFailed");
        await tx.CommitAsync(ct);
        return Outcome<bool>.Success(true);
    }

    public async Task<Outcome<bool>> UnassignAsync(Guid userId, Guid roleId, CancellationToken ct)
    {
        await using var tx = await store.BeginSerializableAsync(ct);
        var user = await store.FindUserByIdAsync(userId);
        if (user is null) return Outcome<bool>.Fail(FailureKind.NotFound, "user_not_found", "UserNotFound");
        var role = await store.FindRoleAsync(roleId);
        if (role is null) return Outcome<bool>.Fail(FailureKind.NotFound, "role_not_found", "RoleNotFound");
        if (await store.IsInRoleAsync(userId, role.Name))
        {
            if (role.NormalizedName == "ADMIN" && user.IsActive &&
                !await store.HasOtherActiveAdminAsync(roleId, userId))
                return Outcome<bool>.Fail(FailureKind.Conflict, "last_admin", "LastAdminProtected");
            if (await store.RemoveUserFromRoleAsync(userId, role.Name) != IdentityWriteResult.Success)
                return Outcome<bool>.Fail(FailureKind.Invalid, "role_operation_failed", "RoleOperationFailed");
        }
        await tx.CommitAsync(ct);
        return Outcome<bool>.Success(true);
    }

    private static bool IsSystemRole(RoleView role) => role.NormalizedName is "ADMIN" or "CUSTOMER" or "COMPANY";
    private static Outcome<T> FailWrite<T>(IdentityWriteResult result) =>
        result == IdentityWriteResult.DuplicateName
            ? Outcome<T>.Fail(FailureKind.Conflict, "duplicate_role", "DuplicateRole")
            : Outcome<T>.Fail(FailureKind.Invalid, "role_operation_failed", "RoleOperationFailed");
}
