using Fluxor;
using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Presentation.Services;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Features.Libraries;

// Reads the saved library at start. Writing it is the LibraryWatcher's job.
public class LibraryEffects(ILibraryStore store, ILibraryFlush watcher)
{
    [EffectMethod]
    public async Task HandleLoad(LibraryLoadAction action, IDispatcher dispatcher)
    {
        Library library;
        try
        {
            // What was edited just before is on disk first, or what is read would take its place. Nothing can be edited from here on.
            await watcher.Flush();
            library = await store.Read();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // An empty library in its place would be written over the one that could not be read.
            dispatcher.Dispatch(new LibraryLoadFailedAction(string.Format(PresentationTexts.TheLibraryCouldNotBeRead, exception.Message)));
            return;
        }

        // An empty one leaves what is open as it is.
        dispatcher.Dispatch(new LibraryLoadedAction(library));
    }
}
