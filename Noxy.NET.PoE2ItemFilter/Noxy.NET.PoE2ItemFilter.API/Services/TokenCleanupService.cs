using Microsoft.Extensions.Options;
using Noxy.NET.PoE2ItemFilter.API.Configurations;
using Noxy.NET.Shared.Server.Interfaces;

namespace Noxy.NET.PoE2ItemFilter.API.Services;

/// <summary>Deletes long expired refresh tokens, at start and then on every tick.</summary>
public class TokenCleanupService(IAccountUnitOfWorkFactory factoryUnitOfWork, IOptions<ConfigCleanup> configCleanup, TimeProvider time, ILogger<TokenCleanupService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using PeriodicTimer timer = new(TimeSpan.FromHours(configCleanup.Value.IntervalHours), time);

        do
        {
            try
            {
                await DeleteExpired(stoppingToken);
            }
            // A failed run must not take the host down; the next tick tries again.
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogError(exception, "Refresh token cleanup failed.");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    public async Task DeleteExpired(CancellationToken cancellationToken = default)
    {
        DateTime expiredBefore = time.GetUtcNow().UtcDateTime.AddDays(-configCleanup.Value.RetentionDays);

        await using IAccountUnitOfWork uow = factoryUnitOfWork.Create();
        await uow.Authentication.DeleteExpiredRefreshTokens(expiredBefore, cancellationToken);
    }
}
