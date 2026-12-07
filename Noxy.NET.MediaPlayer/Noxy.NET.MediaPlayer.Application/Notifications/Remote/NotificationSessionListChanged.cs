using Mediator;
using Noxy.NET.MediaPlayer.Domain.Responses.Remote;

namespace Noxy.NET.MediaPlayer.Application.Notifications.Remote;

// Every session of the account, for every device of the account.
public record NotificationSessionListChanged(Guid UserID, List<ResponseSession> SessionList) : INotification;
