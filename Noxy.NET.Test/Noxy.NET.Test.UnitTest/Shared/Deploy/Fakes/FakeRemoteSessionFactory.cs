using Noxy.NET.Deploy.Interfaces;
using Noxy.NET.Deploy.Models;

namespace Noxy.NET.Test.Shared.Deploy.Fakes;

// Gives a session of its own each time, and keeps what each was made with.
public class FakeRemoteSessionFactory : IRemoteSessionFactory
{
    public List<(ServerSettings Server, FakeRemoteSession Session)> CreatedList { get; } = [];

    // What a session does when something is run on it, with the prompts it was made with.
    public Func<IPrompts?, CancellationToken, Task>? OnRun { get; set; }

    public IRemoteSession Create(ServerSettings server, Func<string, Task> saveHostKey, IPrompts? prompts = null)
    {
        FakeRemoteSession session = new() { OnRun = OnRun is null ? null : (_, token) => OnRun(prompts, token) };
        CreatedList.Add((server, session));
        return session;
    }
}
