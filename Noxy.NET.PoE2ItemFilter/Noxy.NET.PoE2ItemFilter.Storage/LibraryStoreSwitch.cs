using Noxy.NET.PoE2ItemFilter.Application.Exceptions;
using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Application.Models.Sync;
using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Storage;

// Where the library is kept. Signed out: on the device. Signed in: on the server, with the file on the device as its copy and for reading offline.
// Nothing here may come back to the caller's thread: a waiting write is finished while the window closes, which blocks that thread.
public class LibraryStoreSwitch(LibraryStore local, ILibraryRemote remote, IAccountStorage account, LibraryItemCodec codec) : ILibraryStore, ILibrarySync
{
    private const string MessageMoved = "Not saved to the server: the library was changed on another device. Choose Sync now; what you have here is kept in a copy.";
    private const string MessageReplaced = "The library was changed on another device while you had unsent changes. Those are kept in a copy beside the library file.";

    private readonly SemaphoreSlim _gate = new(1, 1);

    // What the server holds, as last seen, so a write sends only what differs without asking first.
    private (string Address, string? Email, LibrarySnapshot Snapshot)? _seen;

    public event Action<string?>? Reported;

    public Task<Library> Read() => Gated(async () =>
    {
        Library cached = await local.Read().ConfigureAwait(false);
        if (await Linked().ConfigureAwait(false) is not { } data) return cached;

        try
        {
            LibrarySnapshot snapshot = await remote.Read().ConfigureAwait(false);
            data = await Current(data).ConfigureAwait(false);
            Remember(data, snapshot);

            // The copy is what it was based on, so anything in it that the server lacks was done here.
            bool isUnmoved = snapshot.Revision == data.Revision;
            IReadOnlyList<LibraryItem> mine = codec.ToItems(cached);
            if (isUnmoved && data.HasUnsent)
            {
                await Send(data, snapshot, mine).ConfigureAwait(false);
                return cached;
            }

            // An empty copy beside a full server is a file that was lost or could not be read, never a wish to delete everything.
            if (isUnmoved && (mine.Count > 0 || snapshot.ItemList.All(x => x.IsDeleted)))
            {
                Reported?.Invoke(null);
                return cached;
            }

            Library server = codec.FromItems(snapshot.ItemList) with { TrashList = cached.TrashList };
            bool isLosing = (data.HasUnsent || data.Revision < 0) && mine.Count > 0 && codec.ChangesBetween(codec.ToItems(server), mine).Count > 0;
            if (isLosing) local.KeepCopy();

            await local.Write(server).ConfigureAwait(false);
            await account.Write(data with { Revision = snapshot.Revision, HasUnsent = false }).ConfigureAwait(false);
            Reported?.Invoke(isLosing && data.HasUnsent ? MessageReplaced : null);

            return server;
        }
        catch (RemoteException exception)
        {
            Reported?.Invoke(exception.Message);
            return cached;
        }
    });

    public Task Write(Library library) => Gated(async () =>
    {
        AccountData? data = await Linked().ConfigureAwait(false);

        // Noted before the file is written, so a crash in between does not hide the change from the next sync.
        if (data is not null) await account.Write(data = data with { HasUnsent = true }).ConfigureAwait(false);

        await local.Write(library).ConfigureAwait(false);
        if (data is null) return true;

        try
        {
            LibrarySnapshot snapshot = Seen(data) ?? await remote.Read().ConfigureAwait(false);
            data = await Current(data).ConfigureAwait(false);
            if (snapshot.Revision != data.Revision)
            {
                Reported?.Invoke(MessageMoved);
                return true;
            }

            await Send(data, snapshot, codec.ToItems(library)).ConfigureAwait(false);
        }
        catch (RemoteException exception)
        {
            Reported?.Invoke($"Saved on this computer, not on the server. {exception.Message}");
        }

        return true;
    });

    public async Task<LibraryCounts> Count()
    {
        LibrarySnapshot snapshot = await remote.Read().ConfigureAwait(false);

        return new(codec.ToItems(await local.Read().ConfigureAwait(false)).Count, snapshot.ItemList.Count(x => !x.IsDeleted));
    }

    public Task Link(bool isAddingMine) => Gated(async () =>
    {
        if (await account.Read().ConfigureAwait(false) is not { IsSignedIn: true }) throw new RemoteException("You are signed out. Sign in again.");

        LibrarySnapshot snapshot = await remote.Read().ConfigureAwait(false);
        if (isAddingMine)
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
        await account.Write(data with { IsLinked = true, Revision = -1, HasUnsent = false }).ConfigureAwait(false);
        _seen = null;

        return true;
    });

    private async Task Send(AccountData data, LibrarySnapshot snapshot, IReadOnlyList<LibraryItem> mine)
    {
        IReadOnlyList<LibraryItem> changeList = codec.ChangesBetween(snapshot.ItemList, mine);
        long revision = snapshot.Revision;

        if (changeList.Count > 0)
        {
            PushResult result = await remote.Push(new(revision, changeList)).ConfigureAwait(false);
            if (!result.IsAccepted)
            {
                Reported?.Invoke(MessageMoved);
                return;
            }

            revision = result.Revision;

            Dictionary<(LibraryItemKindEnum, Guid), LibraryItem> items = snapshot.ItemList.ToDictionary(x => (x.Kind, x.ItemID));
            foreach (LibraryItem item in changeList) items[(item.Kind, item.ItemID)] = item;
            Remember(data, new(revision, [.. items.Values]));
        }

        // Read again: a call to the server may have changed the saved token.
        await account.Write((await Current(data).ConfigureAwait(false)) with { Revision = revision, HasUnsent = false }).ConfigureAwait(false);
        Reported?.Invoke(null);
    }

    private async Task<AccountData?> Linked()
    {
        return await account.Read().ConfigureAwait(false) is { IsSignedIn: true, IsLinked: true } data ? data : null;
    }

    private async Task<AccountData> Current(AccountData fallback)
    {
        return await account.Read().ConfigureAwait(false) ?? fallback;
    }

    private void Remember(AccountData data, LibrarySnapshot snapshot) => _seen = (data.Address, data.Email, snapshot);

    private LibrarySnapshot? Seen(AccountData data)
    {
        return _seen is { } seen && seen.Address == data.Address && seen.Email == data.Email && seen.Snapshot.Revision == data.Revision ? seen.Snapshot : null;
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
