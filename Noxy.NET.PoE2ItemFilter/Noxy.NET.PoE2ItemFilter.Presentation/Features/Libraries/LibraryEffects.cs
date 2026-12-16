using Fluxor;
using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.Shared.UI.Interfaces;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Features.Libraries;

// Reads the saved library at start. Writing it is the LibraryWatcher's job.
public class LibraryEffects(ILibraryStore store, IToastService toasts)
{
    [EffectMethod]
    public async Task HandleLoad(LibraryLoadAction action, IDispatcher dispatcher)
    {
        Library library = new();
        try
        {
            library = await store.Read();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            toasts.ShowError(string.Format(PresentationTexts.TheLibraryCouldNotBeRead, exception.Message));
        }

        // An empty one leaves what is open as it is.
        dispatcher.Dispatch(new LibraryLoadedAction(library));
    }
}
