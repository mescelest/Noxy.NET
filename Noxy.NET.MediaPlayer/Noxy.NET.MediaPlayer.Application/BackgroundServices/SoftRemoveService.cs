using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Noxy.NET.MediaPlayer.Application.Configurations;
using Noxy.NET.MediaPlayer.Application.Interfaces;
using Noxy.NET.MediaPlayer.Application.Interfaces.Services;
using Noxy.NET.Shared.Server.Configurations;

namespace Noxy.NET.MediaPlayer.Application.BackgroundServices;

/// <summary>Hard removes the accounts that were soft removed longer ago than the grace period.</summary>
public class SoftRemoveService(
    IUnitOfWorkFactory factoryUnitOfWork,
    IUserDataRemovalService serviceDataRemoval,
    IOptionsMonitor<ConfigRegistration> configRegistration,
    IOptions<ConfigCleanup> configCleanup,
    TimeProvider time,
    ILogger<SoftRemoveService> logger) : BackgroundService
{
    // The schedule: once at startup, then on every tick of the cleanup interval.
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await TryRemoveExpired(stoppingToken);

        using PeriodicTimer timer = new(TimeSpan.FromHours(configCleanup.Value.IntervalHours), time);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await TryRemoveExpired(stoppingToken);
        }
    }

    // The work. Can be called on its own. One account that fails is logged and the others go on; it is tried again at the next run.
    public async Task RemoveExpired(CancellationToken cancellationToken = default)
    {
        DateTime now = time.GetUtcNow().UtcDateTime;
        DateTime softRemovedBefore = now.AddDays(-configRegistration.CurrentValue.SoftRemoveGraceDays);

        await using IUnitOfWork uow = factoryUnitOfWork.Create();

        foreach (Guid userID in await uow.Admin.GetSoftRemovedBefore(softRemovedBefore, cancellationToken))
        {
            try
            {
                await serviceDataRemoval.Remove(userID, cancellationToken);
                await uow.Admin.MarkUserHardRemoved(userID, now, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogError(exception, "Hard removing the soft removed account {UserID} failed; it is tried again at the next run.", userID);
            }
        }
    }

    // A failed scheduled run must not take the host down; the next tick tries again.
    private async Task TryRemoveExpired(CancellationToken cancellationToken)
    {
        try
        {
            await RemoveExpired(cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "The removal of soft removed accounts failed.");
        }
    }
}
