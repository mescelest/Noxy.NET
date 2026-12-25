using Noxy.NET.MediaPlayer.Domain.Entities;

namespace Noxy.NET.MediaPlayer.Application.Interfaces.Repositories;

public interface IAdminRepository
{
    // The saved setting, or the defaults when nothing has been saved.
    Task<EntityServerSetting> GetServerSetting(CancellationToken cancellationToken = default);
    Task SetGenreSuggestionsEnabled(bool isEnabled, CancellationToken cancellationToken = default);
}
