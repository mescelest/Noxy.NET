using Fluxor;
using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Features.Libraries;

// Reads the saved library at start. Writing it is the LibraryWatcher's job.
public class LibraryEffects(ILibraryStore store)
{
    [EffectMethod]
    public async Task HandleLoad(LibraryLoadAction action, IDispatcher dispatcher)
    {
        Library library = await store.Read();
        dispatcher.Dispatch(new LibraryLoadedAction(library));
    }
}
