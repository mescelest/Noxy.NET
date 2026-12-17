namespace Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;

// Where a picture lives while it is shown: the page keeps it once and gives back a short address for it. What makes the address (a script in the web view) belongs to the app, not to the presentation.
public interface IBlobUriStore : IAsyncDisposable
{
    // Keeps the picture in the data address and returns the short address for it. Throws when the picture cannot be kept, for example when the page is gone.
    Task<string> Create(string dataUri);

    // Lets go of a picture made by Create. A picture that is already gone is harmless.
    Task Revoke(string blobUri);
}
