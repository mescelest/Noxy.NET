using Mediator;
using Noxy.NET.MediaPlayer.Application.Interfaces;
using Noxy.NET.MediaPlayer.Application.Notifications.Media;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Extensions;

namespace Noxy.NET.MediaPlayer.Application.Extensions;

public static class PublisherSongExtension
{
    // Tells the user's devices about the songs changed at or after the given time. Call it after the commit that stamped them, so a device is never told about a change that was not saved.
    public static async Task PublishSongsModifiedSince(this IPublisher publisher, IUnitOfWorkFactory factoryUnitOfWork, Guid userID, DateTime since, CancellationToken cancellationToken)
    {
        await using IUnitOfWork uow = factoryUnitOfWork.Create();

        foreach (EntityMediaFile file in (await uow.Media.GetMediaFileList(userID, cancellationToken)).Where(x => x.TimeModified >= since))
        {
            await publisher.Publish(new NotificationMediaUpdated(userID, file.ToResponse()), cancellationToken);
        }
    }
}
