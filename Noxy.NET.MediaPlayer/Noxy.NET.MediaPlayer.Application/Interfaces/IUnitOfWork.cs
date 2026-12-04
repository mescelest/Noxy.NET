using Noxy.NET.MediaPlayer.Application.Interfaces.Repositories;

namespace Noxy.NET.MediaPlayer.Application.Interfaces;

public interface IUnitOfWork : IAsyncDisposable
{
    IAuthenticationRepository Authentication { get; }
    IAdminRepository Admin { get; }
    IMediaRepository Media { get; }
    IPlaylistRepository Playlist { get; }
    ILyricsRepository Lyrics { get; }
    IMetadataRepository Metadata { get; }
    ISettingRepository Setting { get; }

    Task Commit(CancellationToken cancellationToken = default);
}
