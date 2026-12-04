using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;

namespace Noxy.NET.Test.MediaPlayer.Fakes;

public sealed class FakeClipboardService : IClipboardService
{
    // What was copied, in order.
    public List<string> TextList { get; } = [];

    public Task SetText(string text)
    {
        TextList.Add(text);
        return Task.CompletedTask;
    }
}
