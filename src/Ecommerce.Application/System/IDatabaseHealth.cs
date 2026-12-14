namespace Ecommerce.Application.System;

public interface IDatabaseHealth
{
    Task<bool> CanConnectAsync(CancellationToken cancellationToken);
    string? ProviderName { get; }
}
