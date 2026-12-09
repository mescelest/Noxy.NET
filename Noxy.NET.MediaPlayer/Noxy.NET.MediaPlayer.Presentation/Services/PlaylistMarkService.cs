using Noxy.NET.MediaPlayer.Domain.Responses.Playlist;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Stores;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.MediaPlayer.Presentation.Services;

public class PlaylistMarkService : IPlaylistMarkService
{
    private readonly IMetadataStore _storeMetadata;
    private readonly IPlayerService _servicePlayer;
    private readonly IRemotePlaybackService _serviceRemote;

    private (Guid? PlaylistID, bool IsPlaying) _lastPlaying;

    public PlaylistMarkService(IMetadataStore storeMetadata, IPlayerService servicePlayer, IRemotePlaybackService serviceRemote, IDownloadService serviceDownload, ISyncService serviceSync)
    {
        _storeMetadata = storeMetadata;
        _servicePlayer = servicePlayer;
        _serviceRemote = serviceRemote;

        serviceDownload.Changed += OnChanged;
        serviceSync.Changed += OnChanged;
        servicePlayer.Changed += OnPlayingMayHaveChanged;
        serviceRemote.Changed += OnPlayingMayHaveChanged;
    }

    public event Action? Changed;

    // A device that controls another one shows what that one does.
    private bool IsPlaying => _serviceRemote.Role == PlaybackRoleEnum.Controller ? _serviceRemote.Remote?.State.IsPlaying == true : _servicePlayer.IsPlaying;

    public async Task<Dictionary<Guid, PlaylistMarkEnum>> Get(IReadOnlyCollection<ResponsePlaylist> playlistList)
    {
        Dictionary<Guid, FileSyncStateEnum> stateMap = (await _storeMetadata.GetFileStateList()).ToDictionary(x => x.MediaFileID, x => x.State);

        Guid? playingID = IsPlaying ? _servicePlayer.PlaylistID : null;

        Dictionary<Guid, PlaylistMarkEnum> markMap = [];
        foreach (ResponsePlaylist playlist in playlistList)
        {
            ResponsePlaylistDetail? detail = await _storeMetadata.GetPlaylistDetail(playlist.ID);
            List<Guid>? heldList = detail?.EntryList.Select(x => x.MediaFileID).ToList();
            markMap[playlist.ID] = PlaylistMark.Of(playlist.ID == playingID, playlist.EntryCount, heldList, stateMap);
        }

        return markMap;
    }

    private void OnChanged()
    {
        Changed?.Invoke();
    }

    // The player says it changed at every tick of the position: the marks only follow a change of the playlist or of playing.
    private void OnPlayingMayHaveChanged()
    {
        (Guid? PlaylistID, bool IsPlaying) now = (_servicePlayer.PlaylistID, IsPlaying);
        if (now == _lastPlaying) return;

        _lastPlaying = now;
        Changed?.Invoke();
    }
}
