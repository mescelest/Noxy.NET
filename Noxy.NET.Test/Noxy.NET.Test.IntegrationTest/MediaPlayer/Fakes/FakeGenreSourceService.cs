using Noxy.NET.MediaPlayer.Application.Interfaces.Services;

namespace Noxy.NET.Test.MediaPlayer.Fakes;

public sealed class FakeGenreSourceService : IGenreSourceService
{
    // Null stands for a source that cannot be asked.
    public List<string>? Answer { get; set; } = ["rock", "pop"];

    public List<(string Title, string Artist, string? Album)> CallList { get; } = [];

    public Task<List<string>?> Find(string title, string artist, string? album, CancellationToken cancellationToken = default)
    {
        CallList.Add((title, artist, album));
        return Task.FromResult(Answer);
    }
}
