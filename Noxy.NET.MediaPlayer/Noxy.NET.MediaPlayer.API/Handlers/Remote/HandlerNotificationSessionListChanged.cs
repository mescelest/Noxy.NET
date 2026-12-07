using Microsoft.AspNetCore.SignalR;
using Noxy.NET.MediaPlayer.API.Handlers.Abstractions;
using Noxy.NET.MediaPlayer.API.Hubs;
using Noxy.NET.MediaPlayer.Application.Notifications.Remote;
using Noxy.NET.MediaPlayer.Domain.Enums;

namespace Noxy.NET.MediaPlayer.API.Handlers.Remote;

// The list of sessions is for every device of the account, whichever session it is in: it is how a device finds one to join.
public class HandlerNotificationSessionListChanged(IHubContext<MediaHub> hub, ILogger<HandlerNotificationSessionListChanged> logger) : BaseHandlerNotification<NotificationSessionListChanged>(hub, logger)
{
    protected override Task Push(IHubContext<MediaHub> hub, NotificationSessionListChanged notification, CancellationToken cancellationToken)
    {
        return hub.Clients.User(notification.UserID.ToString()).SendAsync(nameof(MediaHubEventEnum.SessionListChanged), notification.SessionList, cancellationToken);
    }
}
