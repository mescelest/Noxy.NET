using Noxy.NET.PoE2ItemFilter.Application.Models.Sync;

namespace Noxy.NET.PoE2ItemFilter.Application.Interfaces;

public interface ILibrarySync
{
    // After a read or a write that involved the server: null when all is there, else what did not happen.
    event Action<string?>? Reported;

    Task<LibraryCounts> Count();

    // The first sign-in: the library on the device follows the server from now on, after adding to the server what only the device has, when asked.
    Task Link(bool isAddingMine);
}
