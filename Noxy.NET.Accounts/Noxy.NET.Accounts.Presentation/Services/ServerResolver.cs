using System.Text.Json;

namespace Noxy.NET.Accounts.Presentation.Services;

/// <summary>From what is typed in a new tab to the address on the login server to sign in at.</summary>
public class ServerResolver(HttpClient client)
{
    public async Task<string?> Resolve(string typed, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<string> candidates;
        try
        {
            candidates = typed.ServerAddressCandidates();
        }
        catch (ArgumentException)
        {
            return null;
        }

        foreach (string address in candidates)
        {
            ResponseServerStatus? status = await Status(address, cancellationToken);
            // A service says where its accounts are.
            if (status?.AccountsAddress is { } accounts) return address.AcceptAccountsAddress(accounts);
            // The address of an app on the login server was typed.
            if (status?.Name == AccountsConstants.ServerName) return address;
            // The login server's own address was typed: the owner's tab.
            string own = address + AccountsConstants.AccountsPath;
            if ((await Status(own, cancellationToken))?.Name == AccountsConstants.ServerName) return own;
        }

        return null;
    }

    private async Task<ResponseServerStatus?> Status(string address, CancellationToken cancellationToken)
    {
        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(ClientConstants.ProbeTimeoutSeconds));

        try
        {
            using HttpResponseMessage response = await client.GetAsync($"{address}/Auth/Status", timeout.Token);

            return response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<ResponseServerStatus>(timeout.Token) : null;
        }
        catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException or JsonException or NotSupportedException)
        {
            return null;
        }
    }
}
