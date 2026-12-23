using Noxy.NET.PoE2ItemFilter.Application.Exceptions;
using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Application.Models.Sync;

namespace Noxy.NET.Test.PoE2ItemFilter.Fakes;

// A server in memory, with the real server's revision rule.
public class FakeLibraryRemote : ILibraryRemote
{
    private readonly Dictionary<Guid, LibraryItem> _items = [];

    public long Revision { get; private set; }
    public int CallCount { get; private set; }
    public bool IsDown { get; set; }
    public bool IsPushDown { get; set; }
    public IReadOnlyList<LibraryItem> ItemList => [.. _items.Values.OrderBy(x => x.ItemID)];

    public Task<LibrarySnapshot> Read()
    {
        Call();
        return Task.FromResult(new LibrarySnapshot(Revision, ItemList));
    }

    public Task<PushResult> Push(LibraryPush push)
    {
        Call();
        if (IsPushDown) throw new RemoteException("The server could not be reached.");
        if (push.BaseRevision != Revision) return Task.FromResult(new PushResult(false, Revision));

        Put([.. push.ChangeList]);
        return Task.FromResult(new PushResult(true, Revision));
    }

    // As a database made anew would be.
    public void Clear()
    {
        _items.Clear();
        Revision = 0;
    }

    // As another device would.
    public void Put(params LibraryItem[] itemList)
    {
        foreach (LibraryItem item in itemList) _items[item.ItemID] = item;
        Revision++;
    }

    private void Call()
    {
        CallCount++;
        if (IsDown) throw new RemoteException("The server could not be reached.");
    }
}
