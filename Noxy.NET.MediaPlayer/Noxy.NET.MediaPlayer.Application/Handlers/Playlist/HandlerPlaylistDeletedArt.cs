using Mediator;
using Noxy.NET.MediaPlayer.Application.Interfaces.Services;
using Noxy.NET.MediaPlayer.Application.Notifications.Playlist;

namespace Noxy.NET.MediaPlayer.Application.Handlers.Playlist;

public class HandlerPlaylistDeletedArt(IArtStorageService serviceArtStorage) : INotificationHandler<NotificationPlaylistDeleted>
{
    public ValueTask Handle(NotificationPlaylistDeleted notification, CancellationToken cancellationToken)
    {
        serviceArtStorage.DeleteArt(notification.ID);
        return ValueTask.CompletedTask;
    }
}
