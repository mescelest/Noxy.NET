using Noxy.NET.MediaPlayer.Application.Interfaces.Services;
using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;

namespace Noxy.NET.Test.MediaPlayer.Fakes;

public sealed class FakeLyricsSourceService : ILyricsSourceService
{
    // Null stands for a source that cannot be asked.
    public List<ResponseLyricsLookup>? Answer { get; set; } = [new() { Title = "Africa", Artist = "Toto", Album = "Toto IV", DurationSeconds = 295, IsTimed = true, Text = "[00:01.00]I hear the drums" }];

    public List<(string? Title, string? Artist, string? Album)> CallList { get; } = [];

    public Task<List<ResponseLyricsLookup>?> Search(string? title, string? artist, string? album, CancellationToken cancellationToken = default)
    {
        CallList.Add((title, artist, album));
        return Task.FromResult(Answer);
    }
}
