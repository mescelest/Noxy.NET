using Noxy.NET.Deploy.Models;

namespace Noxy.NET.Deploy.Interfaces;

// Makes the session to a server. It connects only when something is first run on it.
public interface IRemoteSessionFactory
{
    // saveHostKey is called when the user trusts the server's host key. Null prompts means the app's own dialogs.
    IRemoteSession Create(ServerSettings server, Func<string, Task> saveHostKey, IPrompts? prompts = null);
}
