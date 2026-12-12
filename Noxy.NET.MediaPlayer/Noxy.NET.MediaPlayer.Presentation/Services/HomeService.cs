using Noxy.NET.MediaPlayer.Domain.Models;
using Noxy.NET.MediaPlayer.Domain.Responses.Playlist;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Extensions;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Stores;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.MediaPlayer.Presentation.Services;

public class HomeService(IMetadataStore storeMetadata, IPlaybackControlService serviceControl, IPlayerService servicePlayer, ILocalQueueStore storeLocalQueue, IRemotePlaybackService serviceRemote, IQueueService serviceQueue) : IHomeService
{
    public async Task<HomeModel> Get()
    {
        List<ResponsePlaylist> playlistList = await storeMetadata.GetPlaylistList();
        List<ResponsePlaylist> recentList = playlistList.TakeRecentlyPlayed(PresentationConstants.HomeRecentCount);

        return new(recentList, await GetContinue(), playlistList.Count > 0);
    }

    private async Task<ContinueInfo?> GetContinue()
    {
        if (!serviceControl.CanContinue) return null;
        if (serviceRemote.Role == PlaybackRoleEnum.Controller) return await GetRemoteContinue();

        LocalQueueSnapshot? snapshot = await storeLocalQueue.Get();
        if (snapshot?.Queue.Current is not { } current) return null;

        // The player steps over an item whose media file is gone (deleted since the queue was saved) and plays the next one that is still there. The card says what will play, and at the saved position only when it is the saved item.
        foreach (QueueItem item in (List<QueueItem>)[current, .. snapshot.Queue.UserQueueList, .. snapshot.Queue.SourceList])
        {
            if (await storeMetadata.GetMediaFile(item.MediaFileID) is { } media) return new(media.Title, media.Artist, item.ItemID == current.ItemID ? PositionOf(current, snapshot) : 0, media.AlbumID, media.Duration);
        }

        return null;
    }

    // A controller has nothing saved of its own to go by: the card is the session's current song, where the active device stands.
    private async Task<ContinueInfo?> GetRemoteContinue()
    {
        if (serviceQueue.Queue.Current is not { } current || await storeMetadata.GetMediaFile(current.MediaFileID) is not { } media) return null;

        // The queue and the player's report arrive apart: when a song ends, the queue can be on the next one while the report still stands at the end of the last. Read after the lookup, so a report that came in meanwhile counts.
        if (serviceRemote.Remote?.State is not { IsPlaying: false } state || state.CurrentItemID != current.ItemID) return null;

        return new(media.Title, media.Artist, serviceRemote.GetPosition().TotalSeconds, media.AlbumID, media.Duration);
    }

    // The saved position is written when playing stops, which happens after the page is told about the pause, so right then it is still the one from before. While the player holds the item (paused, not let go of) its own position is the one that is about to be saved.
    private double PositionOf(QueueItem current, LocalQueueSnapshot snapshot)
    {
        return servicePlayer.IsLoaded && servicePlayer.Current?.ItemID == current.ItemID ? servicePlayer.Position.TotalSeconds : snapshot.PositionSeconds;
    }
}
