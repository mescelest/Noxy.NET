using Mediator;
using Noxy.NET.MediaPlayer.Domain.Responses.Remote;

namespace Noxy.NET.MediaPlayer.Application.Notifications.Remote;

public record NotificationQueueSnapshot(Guid UserID, Guid SessionID, ResponseQueue Queue) : INotification;
