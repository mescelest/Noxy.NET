using Noxy.NET.PoE2ItemFilter.Application.Models.Sync;

namespace Noxy.NET.PoE2ItemFilter.Application.Interfaces;

// The signed-in user's library on the server. Throws RemoteException.
public interface ILibraryRemote
{
    Task<LibrarySnapshot> Read();

    Task<PushResult> Push(LibraryPush push);
}
