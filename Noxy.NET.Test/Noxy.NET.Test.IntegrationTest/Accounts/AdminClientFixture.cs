using Noxy.NET.Accounts.Presentation.Services;
using Noxy.NET.Shared.Interfaces;
using Noxy.NET.Test.SharedClient;

namespace Noxy.NET.Test.Accounts;

// Noxy Admin without its screens, against a login server of its own.
public sealed class AdminClientFixture : IDisposable
{
    public const string Server = "http://localhost";

    public AccountsApiFactory Factory { get; } = new();
    public MemoryKeyValueStore Store { get; } = new();
    public MemorySecretStore Secrets { get; } = new();

    public TabService Tabs()
    {
        HttpClient client = Factory.CreateClient();
        IGoogleSignInService google = new Noxy.NET.Test.MediaPlayer.Fakes.FakeGoogleSignInService();

        return new(client, new(client), new(client, Store, Secrets, google, TimeProvider.System), Store);
    }

    public void Dispose() => Factory.Dispose();
}
