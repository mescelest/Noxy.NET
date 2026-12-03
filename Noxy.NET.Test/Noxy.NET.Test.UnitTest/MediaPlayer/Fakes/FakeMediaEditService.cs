using Noxy.NET.MediaPlayer.Domain.Responses.Media;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;
using Noxy.NET.MediaPlayer.Presentation.Models.FormModel;

namespace Noxy.NET.Test.MediaPlayer.Fakes;

public class FakeMediaEditService(List<string> callLog) : IMediaEditService
{
    // Thrown by the next Edit, when set.
    public Exception? Failure { get; set; }

    public int EditCount { get; private set; }

    public Task Edit(ResponseMediaFile original, FormModelEditMedia model)
    {
        EditCount++;
        callLog.Add("Fields");
        if (Failure is { } failure) throw failure;

        return Task.CompletedTask;
    }
}
