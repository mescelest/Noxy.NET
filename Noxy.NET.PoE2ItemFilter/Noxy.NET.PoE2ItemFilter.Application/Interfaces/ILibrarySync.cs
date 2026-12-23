using Noxy.NET.PoE2ItemFilter.Application.Models.Sync;

namespace Noxy.NET.PoE2ItemFilter.Application.Interfaces;

public interface ILibrarySync
{
    // After a read or a write that involved the server: null when all is there, else what did not happen.
    event Action<string?>? Reported;

    // After a read that merged: what the user has to choose between, empty when nothing.
    event Action<IReadOnlyList<MergeConflict>>? ConflictsFound;

    Task<LibraryCounts> Count();

    // The first sign-in: the library on the device follows the server from now on, after adding to the server what only the device has, when asked.
    Task Link(bool isAddingMine);

    // The device has changes the server has not taken.
    Task<bool> HasUnsent();

    // Sends what is unsent. True when the server has moved, so it takes a read to merge the two.
    Task<bool> Retry();

    // What the user chose; the next read applies it.
    void Answer(IReadOnlyDictionary<MergeStamp, MergeChoiceEnum> answers);
}
