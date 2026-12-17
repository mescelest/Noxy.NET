using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;

namespace Noxy.NET.Test.MediaPlayer.Fakes;

public sealed class FakeBlobUriStore : IBlobUriStore
{
    private int _count;

    // The data strings a blob was made from, in order.
    public List<string> CreateList { get; } = [];

    // The blob addresses that were let go, in order.
    public List<string> RevokeList { get; } = [];

    // Every call in the order it happened: "create" or "revoke".
    public List<string> CallList { get; } = [];

    // Makes Create throw, as a WebView that is gone does.
    public bool FailCreate { get; set; }

    // When set, Create makes its address at once but finishes only when it is released, so a test can have a blob being made while something else happens.
    public TaskCompletionSource? Gate { get; set; }

    public async Task<string> Create(string dataUri)
    {
        if (FailCreate) throw new InvalidOperationException("The WebView is gone.");

        CreateList.Add(dataUri);
        CallList.Add("create");
        string blobUri = $"blob:fake/{++_count}";
        if (Gate is { } gate) await gate.Task;

        return blobUri;
    }

    public Task Revoke(string blobUri)
    {
        RevokeList.Add(blobUri);
        CallList.Add("revoke");

        return Task.CompletedTask;
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
