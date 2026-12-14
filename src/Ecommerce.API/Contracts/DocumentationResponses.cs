namespace Ecommerce.API.Contracts;

// Explicit documentation contracts for existing anonymous response objects.
public record UserResponse(Guid Id, string FullName, string Email, string[] Roles);
public record CurrentUserResponse(Guid Id, string FullName, string Email, string[] Roles,
    Ecommerce.Application.Identity.UserCompanyView[] Companies);
public record RoleResponse(Guid Id, string Name);
public record PingResponse(string Message, DateTime Utc);
public record DatabaseResponse(bool Connected, string Provider);
public record DatabaseUnavailableResponse(bool Connected, string Message);
