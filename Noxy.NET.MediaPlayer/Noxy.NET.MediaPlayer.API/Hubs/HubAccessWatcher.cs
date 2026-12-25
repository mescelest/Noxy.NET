using System.Collections.Concurrent;
using Microsoft.AspNetCore.SignalR;

namespace Noxy.NET.MediaPlayer.API.Hubs;

/// <summary>A connection is let in once, and lives on. This closes those whose person the login server no longer lets in.</summary>
public class HubAccessWatcher(TokenChecker checker, TimeProvider time, ILogger<HubAccessWatcher> logger) : BackgroundService
{
    private readonly ConcurrentDictionary<string, (Guid UserID, HubCallerContext Context)> _connections = new();

    public void Add(Guid userID, HubCallerContext context) => _connections[context.ConnectionId] = (userID, context);

    public void Remove(string connectionID) => _connections.TryRemove(connectionID, out _);

    // While the login server is away nothing is closed: nobody can be banned or lose a role then.
    public async Task Sweep(CancellationToken cancellationToken = default)
    {
        foreach (IGrouping<Guid, HubCallerContext> person in _connections.Values.GroupBy(x => x.UserID, x => x.Context))
        {
            if (await checker.CheckUser(person.Key, cancellationToken) is not { } check || check is { IsValid: true, HasAccess: true }) continue;

            foreach (HubCallerContext context in person) context.Abort();
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using PeriodicTimer timer = new(TokenChecker.Memory, time);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await Sweep(stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogError(exception, "The open connections could not be checked.");
            }
        }
    }
}
