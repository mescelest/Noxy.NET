namespace Noxy.NET.Accounts.Presentation.Services;

/// <summary>Each tab has a sign-in of its own: the shared session, over storage keys that end in the tab's ID.</summary>
public class TabSessionFactory(HttpClient client, IKeyValueStore store, ISecretStore secrets, IGoogleSignInService serviceGoogle, TimeProvider time)
{
    // No sign-up here, so a Google sign-in may only make the owner's account.
    private static readonly ClientIdentity Identity = new("Noxy Admin", AccountsConstants.ServerName, true);

    public ISessionService Create(Guid tabID, string address)
    {
        ClientKeys keys = KeysOf(tabID);
        ServerAddressStorage addresses = new(store, keys);
        addresses.SetAddress(address);

        return new SessionService(new AuthApiClient(client, addresses, Identity), serviceGoogle, new SessionStorage(secrets, keys), addresses, time);
    }

    /// <summary>Signs the tab out here and on the server, and removes what was kept for it.</summary>
    public async Task Forget(Guid tabID, string address, ISessionService session)
    {
        ClientKeys keys = KeysOf(tabID);

        try
        {
            if (await new SessionStorage(secrets, keys).GetRefreshToken() is { } token)
            {
                using HttpResponseMessage response = await client.PostAsJsonAsync($"{address}/Auth/SignOut", new RequestRefresh { RefreshToken = token });
            }
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            // Not reachable: the token is forgotten here all the same, and runs out there by itself.
        }

        await session.SignOut();
        store.Remove(keys.ServerAddress);
        store.Remove(keys.ServerAddressList);
    }

    private static ClientKeys KeysOf(Guid tabID)
    {
        return new($"tab-{tabID:N}-address", $"tab-{tabID:N}-address-list", $"tab-{tabID:N}-refresh", $"tab-{tabID:N}-method");
    }
}
