using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Ecommerce.Infrastructure.Persistence;

/// <summary>
/// A value built from the database and kept in memory. Only the very first request waits for the build. After
/// <c>lifetime</c> the next request starts a rebuild in the background and keeps getting the previous value until
/// the new one is ready, so no Customer request pays for rebuilding the catalog. A failed rebuild keeps the previous
/// value and is retried after another <c>lifetime</c>.
/// </summary>
internal sealed class RefreshingValue<T>(
    TimeSpan lifetime,
    IServiceScopeFactory scopes,
    TimeProvider clock,
    ILogger logger,
    Func<IServiceProvider, CancellationToken, Task<T>> build) where T : class
{
    private readonly SemaphoreSlim firstBuild = new(1, 1);
    private readonly object gate = new();
    private T? value;
    private DateTimeOffset builtAt;
    private Task? refreshing;

    public async Task<T> GetAsync(CancellationToken ct)
    {
        var current = Volatile.Read(ref value);
        if (current is null)
        {
            await firstBuild.WaitAsync(ct);
            try
            {
                if (value is null)
                {
                    var built = await BuildAsync(ct);
                    lock (gate) { builtAt = clock.GetUtcNow(); Volatile.Write(ref value, built); }
                }
                return value!;
            }
            finally { firstBuild.Release(); }
        }
        lock (gate)
        {
            if (clock.GetUtcNow() - builtAt >= lifetime && refreshing is null or { IsCompleted: true })
                refreshing = Task.Run(RefreshAsync, CancellationToken.None);
        }
        return current;
    }

    private async Task RefreshAsync()
    {
        try
        {
            var built = await BuildAsync(CancellationToken.None);
            lock (gate) { builtAt = clock.GetUtcNow(); Volatile.Write(ref value, built); }
        }
        catch (Exception e)
        {
            logger.LogError(e, "Rebuilding {Value} failed; the previous copy stays in use.", typeof(T).Name);
            lock (gate) builtAt = clock.GetUtcNow();
        }
    }

    private async Task<T> BuildAsync(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await build(scope.ServiceProvider, ct);
    }
}
