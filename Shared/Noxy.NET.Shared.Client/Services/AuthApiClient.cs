using System.Net;
using System.Text.Json;

namespace Noxy.NET.Shared.Client;

public class AuthApiClient(HttpClient client, IServerAddressStorage storageServerAddress, ClientIdentity identity) : IAuthApiClient
{
    private const string SignUpPath = "/Auth/SignUp";
    private const string SignInPath = "/Auth/SignIn";
    private const string GooglePath = "/Auth/Google";
    private const string RefreshPath = "/Auth/Refresh";
    private const string RegistrationModePath = "/Auth/RegistrationMode";
    private const string StatusPath = "/Auth/Status";

    // The service in use and the accounts it named, so the status is asked once.
    private (string Service, string Accounts)? _accounts;

    public async Task<string> GetAccountsAddress()
    {
        string service = await storageServerAddress.GetAddress() ?? throw new ServerAddressMissingException();
        if (_accounts is { } known && known.Service == service) return known.Accounts;

        using HttpResponseMessage response = await client.GetAsync($"{service}{StatusPath}");
        // A server with no status at all holds its accounts itself.
        if (response.StatusCode == HttpStatusCode.NotFound) return service;
        if (!response.IsSuccessStatusCode) throw await response.ToApiException();

        ResponseServerStatus status;
        try
        {
            status = await response.Content.ReadFromJsonAsync<ResponseServerStatus>() ?? throw Unreadable();
        }
        catch (Exception exception) when (exception is JsonException or NotSupportedException)
        {
            throw Unreadable();
        }

        string accounts = status.AccountsAddress is null ? service : service.AcceptAccountsAddress(status.AccountsAddress) ?? throw new ApiException(HttpStatusCode.BadGateway, ClientTexts.AccountsAddressRefused);
        _accounts = (service, accounts);

        return accounts;
    }

    public async Task<ResponseAuthentication> SignUp(string email, string password, string? inviteCode = null, string? setupKey = null)
    {
        return await Post(SignUpPath, new RequestSignUp { Email = email, Password = password, InviteCode = inviteCode, SetupKey = setupKey });
    }

    public async Task<ResponseAuthentication> SignIn(string email, string password)
    {
        return await Post(SignInPath, new RequestSignIn { Email = email, Password = password });
    }

    public async Task<ResponseAuthentication> SignInGoogle(string idToken, string? inviteCode = null)
    {
        return await Post(GooglePath, new RequestSignInGoogle { IdToken = idToken, InviteCode = inviteCode, IsSignInOnly = identity.IsSignInOnly });
    }

    public async Task<ResponseAuthentication> Refresh(string refreshToken)
    {
        return await Post(RefreshPath, new RequestRefresh { RefreshToken = refreshToken });
    }

    public async Task<RegistrationModeEnum> GetRegistrationMode()
    {
        string address = await GetAccountsAddress();

        using HttpResponseMessage response = await client.GetAsync($"{address}{RegistrationModePath}");
        if (!response.IsSuccessStatusCode) throw await response.ToApiException();

        return (await response.Content.ReadFromJsonAsync<ResponseRegistrationMode>() ?? throw Unreadable()).Mode;
    }

    public async Task<bool> Probe(string address, CancellationToken cancellationToken = default)
    {
        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(ClientConstants.ProbeTimeoutSeconds));

        try
        {
            using HttpResponseMessage response = await client.GetAsync($"{address}{StatusPath}", timeout.Token);
            if (!response.IsSuccessStatusCode) return false;

            ResponseServerStatus? status = await response.Content.ReadFromJsonAsync<ResponseServerStatus>(timeout.Token);

            return status?.Name == identity.ServerName;
        }
        catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException or JsonException or NotSupportedException)
        {
            return false;
        }
    }

    private static ApiException Unreadable() => new(HttpStatusCode.BadGateway, "The server sent an answer the app cannot read.");

    // The address is read for every call, so a changed address applies to the next one. No bearer token is sent.
    private async Task<ResponseAuthentication> Post<TRequest>(string path, TRequest request)
    {
        string address = await GetAccountsAddress();

        using HttpResponseMessage response = await client.PostAsJsonAsync($"{address}{path}", request);
        if (!response.IsSuccessStatusCode) throw await response.ToApiException();

        return await response.Content.ReadFromJsonAsync<ResponseAuthentication>() ?? throw Unreadable();
    }
}
