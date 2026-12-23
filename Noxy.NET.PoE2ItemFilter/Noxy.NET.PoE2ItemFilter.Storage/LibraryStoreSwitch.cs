using Noxy.NET.PoE2ItemFilter.Application.Exceptions;
using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Application.Models.Sync;
using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Storage;

// Where the library is kept. Signed out: on the device. Signed in: on the server, with the file on the device as its copy and for reading offline.
// Nothing here may come back to the caller's thread: a waiting write is finished while the window closes, which blocks that thread.
public class LibraryStoreSwitch(LibraryStore local, ILibraryRemote remote, IAccountStorage account, LibraryItemCodec codec, LibraryBaseStore baseStore, LibraryMerger merger) : ILibraryStore, ILibrarySync
{
    // A server that moves between the merge and the push is merged with again, this many times.
    private const int MergeAttempts = 3;

    private static string MessageMoved => StorageTexts.NotSavedToTheServerThe;

    private readonly SemaphoreSlim _gate = new(1, 1);

    // Kept until a merge leaves nothing to ask: one answer can raise another question.
    private readonly Dictionary<MergeStamp, MergeChoiceEnum> _answers = [];
    private bool _isAsking;

    public event Action<string?>? Reported;
    public event Action<IReadOnlyList<MergeConflict>>? ConflictsFound;

    public Task<Library> Read() => Gated(async () =>
    {
        Library cached = await local.Read().ConfigureAwait(false);
        if (await Linked().ConfigureAwait(false) is not { } data) return cached;

        // Before the server is asked, so a lost file is back even while the server cannot be reached.
        if (await Base(data).ConfigureAwait(false) is { } known && IsLost(cached, known))
        {
            cached = codec.FromItems(known.ItemList);
            await local.Write(cached).ConfigureAwait(false);
        }

        try
        {
            for (int attempt = 0; attempt < MergeAttempts; attempt++)
            {
                LibrarySnapshot snapshot = await remote.Read().ConfigureAwait(false);
                data = await Current(data).ConfigureAwait(false);
                List<LibraryItem> theirs = [.. snapshot.ItemList.Where(x => !x.IsDeleted)];
                IReadOnlyList<LibraryItem> mine = codec.ToItems(cached);

                if (await Base(data).ConfigureAwait(false) is not { } before) return await Take(data, snapshot.Revision, theirs, cached, mine).ConfigureAwait(false);

                // On a database made anew nothing was ever deleted: the two are put together.
                MergeResult result = merger.Merge(IsOfServer(before, snapshot) ? before.ItemList : [], mine, theirs, _answers);
                if (result.ConflictList.Count > 0)
                {
                    _isAsking = true;
                    Reported?.Invoke(null);
                    ConflictsFound?.Invoke(result.ConflictList);
                    return cached;
                }

                // Written before the base moves: after a crash in between, both sides of the next merge have the same changes.
                if (codec.ChangesBetween(mine, result.ItemList).Count > 0)
                {
                    cached = codec.FromItems(result.ItemList) with { TrashList = cached.TrashList };
                    await local.Write(cached).ConfigureAwait(false);
                }

                await baseStore.Write(new(data.Address, data.Email, snapshot.Revision, theirs)).ConfigureAwait(false);
                Settled();

                if (await Send(data, new(data.Address, data.Email, snapshot.Revision, snapshot.ItemList), result.ItemList).ConfigureAwait(false))
                {
                    Reported?.Invoke(null);
                    return cached;
                }
            }

            Reported?.Invoke(MessageMoved);
            return cached;
        }
        catch (RemoteException exception)
        {
            Reported?.Invoke(exception.Message);
            return cached;
        }
    });

    // Never merges and never changes the copy: what the app holds would no longer be what is on disk.
    public Task Write(Library library) => Gated(async () =>
    {
        await local.Write(library).ConfigureAwait(false);
        if (await Linked().ConfigureAwait(false) is not { } data) return true;

        try
        {
            if (await Base(data).ConfigureAwait(false) is { } before)
            {
                IReadOnlyList<LibraryItem> mine = codec.ToItems(library);

                // With nothing to send the server was not asked, so what was said about it stands.
                if (codec.ChangesBetween(before.ItemList, mine).Count == 0) return true;

                if (await Send(data, before, mine).ConfigureAwait(false))
                {
                    Reported?.Invoke(null);
                    return true;
                }
            }

            // While the user is choosing, the banner says why nothing is sent.
            if (!_isAsking) Reported?.Invoke(MessageMoved);
        }
        catch (RemoteException exception)
        {
            Reported?.Invoke(string.Format(StorageTexts.SavedOnThisComputerNotOn, exception.Message));
        }

        return true;
    });

    public Task<bool> HasUnsent() => Gated(async () =>
    {
        if (await Linked().ConfigureAwait(false) is not { } data) return false;
        if (await Base(data).ConfigureAwait(false) is not { } before) return true;

        Library library = await local.Read().ConfigureAwait(false);

        return IsLost(library, before) || codec.ChangesBetween(before.ItemList, codec.ToItems(library)).Count > 0;
    });

    public Task<bool> Retry() => Gated(async () =>
    {
        if (await Linked().ConfigureAwait(false) is not { } data) return false;
        if (await Base(data).ConfigureAwait(false) is not { } before) return true;

        Library library = await local.Read().ConfigureAwait(false);
        if (IsLost(library, before)) return true;

        try
        {
            IReadOnlyList<LibraryItem> mine = codec.ToItems(library);
            if (codec.ChangesBetween(before.ItemList, mine).Count == 0) return false;
            if (!await Send(data, before, mine).ConfigureAwait(false)) return true;

            Reported?.Invoke(null);
        }
        catch (RemoteException exception)
        {
            Reported?.Invoke(string.Format(StorageTexts.SavedOnThisComputerNotOn, exception.Message));
        }

        return false;
    });

    public void Answer(IReadOnlyDictionary<MergeStamp, MergeChoiceEnum> answers)
    {
        foreach ((MergeStamp stamp, MergeChoiceEnum choice) in answers) _answers[stamp] = choice;
    }

    public async Task<LibraryCounts> Count()
    {
        LibrarySnapshot snapshot = await remote.Read().ConfigureAwait(false);

        return new(codec.ToItems(await local.Read().ConfigureAwait(false)).Count, snapshot.ItemList.Count(x => !x.IsDeleted));
    }

    public Task Link(bool isAddingMine) => Gated(async () =>
    {
        if (await account.Read().ConfigureAwait(false) is not { IsSignedIn: true }) throw new RemoteException("You are signed out. Sign in again.");

        LibrarySnapshot snapshot = await remote.Read().ConfigureAwait(false);

        // A base of this account: the next read merges, which keeps the edits to what the server has too.
        bool isMerging = isAddingMine && await Base((await account.Read().ConfigureAwait(false))!).ConfigureAwait(false) is { } before && IsOfServer(before, snapshot);
        if (isAddingMine && !isMerging)
        {
            // What the server has, or had and deleted, is left as it is.
            HashSet<(LibraryItemKindEnum, Guid)> known = [.. snapshot.ItemList.Select(x => (x.Kind, x.ItemID))];
            List<LibraryItem> missing = [.. codec.ToItems(await local.Read().ConfigureAwait(false)).Where(x => !known.Contains((x.Kind, x.ItemID)))];

            if (missing.Count > 0 && !(await remote.Push(new(snapshot.Revision, missing)).ConfigureAwait(false)).IsAccepted)
            {
                throw new RemoteException("The library on the server changed meanwhile. Try again.");
            }
        }

        AccountData data = (await account.Read().ConfigureAwait(false))!;
        await account.Write(data with { IsLinked = true }).ConfigureAwait(false);

        // Without one, what the server has is taken as it is at the first read.
        if (!isMerging) baseStore.Delete();
        _answers.Clear();
        _isAsking = false;

        return true;
    });

    // With nothing both started from, the server's library is taken, and what that loses is kept in a copy.
    private async Task<Library> Take(AccountData data, long revision, List<LibraryItem> theirs, Library cached, IReadOnlyList<LibraryItem> mine)
    {
        Library server = codec.FromItems(theirs) with { TrashList = cached.TrashList };
        bool isLosing = mine.Count > 0 && codec.ChangesBetween(codec.ToItems(server), mine).Count > 0;
        if (isLosing) local.KeepCopy();

        await local.Write(server).ConfigureAwait(false);
        await baseStore.Write(new(data.Address, data.Email, revision, theirs)).ConfigureAwait(false);
        Settled();
        Reported?.Invoke(isLosing ? StorageTexts.TheServersLibraryWasTaken : null);

        return server;
    }

    private void Settled()
    {
        _answers.Clear();
        _isAsking = false;
        ConflictsFound?.Invoke([]);
    }

    // Pushes what differs from what the server holds. False when the server has moved on since.
    private async Task<bool> Send(AccountData data, LibraryBase server, IReadOnlyList<LibraryItem> mine)
    {
        IReadOnlyList<LibraryItem> changeList = codec.ChangesBetween(server.ItemList, mine);
        if (changeList.Count == 0) return true;

        PushResult result = await remote.Push(new(server.Revision, changeList)).ConfigureAwait(false);
        if (!result.IsAccepted) return false;

        Dictionary<(LibraryItemKindEnum, Guid), LibraryItem> items = server.ItemList.ToDictionary(x => (x.Kind, x.ItemID));
        foreach (LibraryItem item in changeList) items[(item.Kind, item.ItemID)] = item;

        await baseStore.Write(new(data.Address, data.Email, result.Revision, [.. items.Values.Where(x => !x.IsDeleted)])).ConfigureAwait(false);

        return true;
    }

    // A copy with nothing in it, not even trash, where there was something: a file that was lost or damaged, never a wish to delete everything.
    private bool IsLost(Library library, LibraryBase before) => before.ItemList.Count > 0 && library.TrashList.Count == 0 && codec.ToItems(library).Count == 0;

    // The server keeps a row for everything it ever had, deleted or not. One without a row for what was seen there is another database.
    private static bool IsOfServer(LibraryBase before, LibrarySnapshot snapshot)
    {
        HashSet<(LibraryItemKindEnum, Guid)> known = [.. snapshot.ItemList.Select(x => (x.Kind, x.ItemID))];

        return before.ItemList.All(x => known.Contains((x.Kind, x.ItemID)));
    }

    // Null when there is none of this account.
    private async Task<LibraryBase?> Base(AccountData data)
    {
        return await baseStore.Read().ConfigureAwait(false) is { } before && before.Address == data.Address && before.Email == data.Email ? before : null;
    }

    private async Task<AccountData?> Linked()
    {
        return await account.Read().ConfigureAwait(false) is { IsSignedIn: true, IsLinked: true } data ? data : null;
    }

    private async Task<AccountData> Current(AccountData fallback)
    {
        return await account.Read().ConfigureAwait(false) ?? fallback;
    }

    private async Task<T> Gated<T>(Func<Task<T>> action)
    {
        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            return await action().ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }
}
