using Noxy.NET.MediaPlayer.Application.Interfaces.Repositories;
using Noxy.NET.Shared.Server.Interfaces;

namespace Noxy.NET.MediaPlayer.Application.Interfaces;

public interface IUnitOfWork : IAccountUnitOfWork
{
    IAdminRepository Admin { get; }
    IMediaRepository Media { get; }
    IPlaylistRepository Playlist { get; }
    ILyricsRepository Lyrics { get; }
    IMetadataRepository Metadata { get; }
    ISettingRepository Setting { get; }
}
