using Microsoft.AspNetCore.SignalR;
using Noxy.NET.MediaPlayer.API.Handlers.Abstractions;
using Noxy.NET.MediaPlayer.API.Hubs;
using Noxy.NET.MediaPlayer.Application.Interfaces.Services;
using Noxy.NET.MediaPlayer.Application.Notifications.Remote;
using Noxy.NET.MediaPlayer.Domain.Enums;

namespace Noxy.NET.MediaPlayer.API.Handlers.Remote;

// Only the devices that are in the session hear of it: another session of the same account is somebody else's music.
public class HandlerNotificationQueueSnapshot(IHubContext<MediaHub> hub, IDeviceRegistryService serviceDeviceRegistry, ILogger<HandlerNotificationQueueSnapshot> logger) : BaseHandlerNotification<NotificationQueueSnapshot>(hub, logger)
{
    protected override Task Push(IHubContext<MediaHub> hub, NotificationQueueSnapshot notification, CancellationToken cancellationToken)
    {
        return hub.Clients.Clients(serviceDeviceRegistry.GetConnectionIDList(notification.UserID, notification.SessionID)).SendAsync(nameof(MediaHubEventEnum.QueueSnapshot), notification.Queue, cancellationToken);
    }
}
