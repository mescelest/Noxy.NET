using Noxy.NET.MediaPlayer.Application.Interfaces.Repositories;
using Noxy.NET.MediaPlayer.Domain.Entities;

namespace Noxy.NET.Test.MediaPlayer.Fakes;

public sealed class FakeAdminRepository(FakeStore store) : IAdminRepository
{
    public Task<EntityServerSetting> GetServerSetting(CancellationToken cancellationToken = default)
    {
        return Task.FromResult(new EntityServerSetting { GenreSuggestionsEnabled = store.ServerSetting.GenreSuggestionsEnabled });
    }

    public Task SetGenreSuggestionsEnabled(bool isEnabled, CancellationToken cancellationToken = default)
    {
        store.ServerSetting.GenreSuggestionsEnabled = isEnabled;
        return Task.CompletedTask;
    }
}
