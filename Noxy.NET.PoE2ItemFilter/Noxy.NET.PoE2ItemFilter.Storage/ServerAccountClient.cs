using System.Buffers.Text;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Noxy.NET.PoE2ItemFilter.Application.Exceptions;
using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Application.Models.Publications;
using Noxy.NET.PoE2ItemFilter.Application.Models.Sync;
using Noxy.NET.Shared.Interfaces;

namespace Noxy.NET.PoE2ItemFilter.Storage;

// The server over HTTP: the library of the signed-in user and publications. The account is on the login server the server names.
// The access token lives only in memory.
// Nothing here may come back to the caller's thread: a waiting write is finished while the window closes, which blocks that thread.
public class ServerAccountClient(HttpClient client, IAccountStorage storage, IGoogleSignInService google) : ILibraryRemote, IAccountSession, IPublicationRemote
{
    private static string MessageUnreachable => StorageTexts.TheServerCouldNotBeReached;
    private static string MessageSignedOut => StorageTexts.YouAreSignedOutSignIn;
    private static string MessageUnreadable => StorageTexts.TheServerSentAnAnswerThe;
    private const int PublicationListLimit = 500;

    // A refresh token works once, so calls that arrive together share one refresh.
    private readonly SemaphoreSlim _refreshGate = new(1, 1);

    private string? _accessToken;

    // The server last asked where its accounts are, and its answer.
    private (string Server, string Accounts)? _accounts;

    #region -- Account --

    public async Task SignUp(string address, string email, string password, string? inviteCode)
    {
        await Enter(address, "/Auth/SignUp", email, new RequestSignUp { Email = email, Password = password, InviteCode = inviteCode }).ConfigureAwait(false);
    }

    public async Task SignIn(string address, string email, string password)
    {
        await Enter(address, "/Auth/SignIn", email, new RequestSignIn { Email = email, Password = password }).ConfigureAwait(false);
    }

    public async Task<bool> SignInWithGoogle(string address, string? inviteCode)
    {
        // A bad address is said before the browser opens.
        string server = Normalize(address);
        if (await google.GetIdToken(CancellationToken.None).ConfigureAwait(false) is not { } idToken) return false;

        await Enter(server, "/Auth/Google", EmailOf(idToken), new RequestSignInGoogle { IdToken = idToken, InviteCode = inviteCode }).ConfigureAwait(false);

        return true;
    }

    public async Task SignOut()
    {
        _accessToken = null;
        if (await storage.Read().ConfigureAwait(false) is { } data) await storage.Write(data with { RefreshToken = null, IsLinked = false }).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<ResponseInvite>?> GetInviteList()
    {
        using HttpResponseMessage response = await SendAccount(HttpMethod.Get, "/Invites", null).ConfigureAwait(false);
        if (response.StatusCode == HttpStatusCode.Forbidden) return null;

        return await ReadBody<List<ResponseInvite>>(response).ConfigureAwait(false);
    }

    public async Task<ResponseInviteOptions> GetInviteOptions()
    {
        using HttpResponseMessage response = await SendAccount(HttpMethod.Get, "/Invites/Options", null).ConfigureAwait(false);

        return await ReadBody<ResponseInviteOptions>(response).ConfigureAwait(false);
    }

    public async Task<ResponseInviteCreated> CreateInvite(string email, int expiryMinutes)
    {
        using HttpResponseMessage response = await SendAccount(HttpMethod.Post, "/Invites", new RequestInviteCreate { Email = email, ExpiryMinutes = expiryMinutes }).ConfigureAwait(false);

        return await ReadBody<ResponseInviteCreated>(response).ConfigureAwait(false);
    }

    public async Task RevokeInvite(Guid id)
    {
        using HttpResponseMessage response = await SendAccount(HttpMethod.Delete, $"/Invites/{id}", null).ConfigureAwait(false);
        await Ensure(response).ConfigureAwait(false);
    }

    public async Task<ResponseAccess> GetAccess()
    {
        using HttpResponseMessage response = await SendAccount(HttpMethod.Get, "/Access", null).ConfigureAwait(false);

        return await ReadBody<ResponseAccess>(response).ConfigureAwait(false);
    }

    public async Task RequestAccess()
    {
        using HttpResponseMessage response = await SendAccount(HttpMethod.Post, "/Access/Request", null).ConfigureAwait(false);
        await Ensure(response).ConfigureAwait(false);
    }

    public async Task RedeemCode(string code)
    {
        using HttpResponseMessage response = await SendAccount(HttpMethod.Post, "/Access/Redeem", new RequestRedeemCode { Code = code }).ConfigureAwait(false);
        await Ensure(response).ConfigureAwait(false);
    }

    #endregion -- Account --

    #region -- Library --

    public async Task<LibrarySnapshot> Read()
    {
        using HttpResponseMessage response = await Send(HttpMethod.Get, "/library", null).ConfigureAwait(false);

        return await ReadBody<LibrarySnapshot>(response).ConfigureAwait(false);
    }

    public async Task<PushResult> Push(LibraryPush push)
    {
        using HttpResponseMessage response = await Send(HttpMethod.Put, "/library", push).ConfigureAwait(false);

        // A refused push answers with the server's revision, not with a problem.
        if (response.StatusCode == HttpStatusCode.Conflict) return await Parse<PushResult>(response).ConfigureAwait(false);

        return await ReadBody<PushResult>(response).ConfigureAwait(false);
    }

    #endregion -- Library --

    #region -- Publications --

    public async Task<string?> GetPublisherName()
    {
        using HttpResponseMessage response = await Send(HttpMethod.Get, "/publisher", null).ConfigureAwait(false);

        return (await ReadBody<PublisherName>(response).ConfigureAwait(false)).Name;
    }

    public async Task SetPublisherName(string name)
    {
        using HttpResponseMessage response = await Send(HttpMethod.Put, "/publisher", new PublisherName(name)).ConfigureAwait(false);
        await Ensure(response).ConfigureAwait(false);
    }

    public async Task<PublicationInfo> Publish(PublicationPublish publish)
    {
        using HttpResponseMessage response = await Send(HttpMethod.Post, "/publications", publish).ConfigureAwait(false);

        return await ReadBody<PublicationInfo>(response).ConfigureAwait(false);
    }

    public async Task<PublicationInfo> ReadPublication(Guid id)
    {
        using HttpResponseMessage response = await Send(HttpMethod.Get, $"/publications/{id}", null).ConfigureAwait(false);

        return await ReadBody<PublicationInfo>(response).ConfigureAwait(false);
    }

    public async Task<PublicationSearchResult> Search(PublicationSearch search)
    {
        string kind = search.Kind is { } value ? $"&kind={value}" : string.Empty;
        string path = $"/publications?text={Uri.EscapeDataString(search.Text)}{kind}&mine={(search.IsMine ? "true" : "false")}&page={search.Page}";
        using HttpResponseMessage response = await Send(HttpMethod.Get, path, null).ConfigureAwait(false);

        return await ReadBody<PublicationSearchResult>(response).ConfigureAwait(false);
    }

    public async Task<PublicationVersion> ReadVersion(Guid id, int number)
    {
        using HttpResponseMessage response = await Send(HttpMethod.Get, $"/publications/{id}/versions/{number}", null).ConfigureAwait(false);

        return await ReadBody<PublicationVersion>(response).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<PublicationInfo>> ReadPublicationList(IReadOnlyList<Guid> idList)
    {
        List<PublicationInfo> list = [];
        foreach (Guid[] chunk in idList.Chunk(PublicationListLimit))
        {
            using HttpResponseMessage response = await Send(HttpMethod.Post, "/publications/latest", chunk).ConfigureAwait(false);
            list.AddRange(await ReadBody<List<PublicationInfo>>(response).ConfigureAwait(false));
        }

        return list;
    }

    public async Task Unpublish(Guid id)
    {
        using HttpResponseMessage response = await Send(HttpMethod.Delete, $"/publications/{id}", null).ConfigureAwait(false);
        await Ensure(response).ConfigureAwait(false);
    }

    private record PublisherName(string? Name);

    #endregion -- Publications --

    private async Task Enter<TRequest>(string address, string path, string email, TRequest request)
    {
        string server = Normalize(address);

        string accounts = await AccountsOf(server).ConfigureAwait(false);

        using HttpResponseMessage response = await Transmit(() => new(HttpMethod.Post, accounts + path) { Content = JsonContent.Create(request) }).ConfigureAwait(false);
        ResponseAuthentication tokens = await ReadBody<ResponseAuthentication>(response).ConfigureAwait(false);

        _accessToken = tokens.AccessToken;
        await storage.Write(new(server, email, tokens.RefreshToken, false)).ConfigureAwait(false);
    }

    // Where the server's accounts are. The password goes there, so a server reached over https may not send it on unencrypted.
    private async Task<string> AccountsOf(string server)
    {
        if (_accounts is { } known && known.Server == server) return known.Accounts;

        using HttpResponseMessage response = await Transmit(() => new(HttpMethod.Get, server + "/Auth/Status")).ConfigureAwait(false);
        string? named = (await ReadBody<ResponseServerStatus>(response).ConfigureAwait(false)).AccountsAddress;
        if (!Uri.TryCreate(named, UriKind.Absolute, out Uri? uri) || (uri.Scheme != Uri.UriSchemeHttps && (uri.Scheme != Uri.UriSchemeHttp || server.StartsWith("https:", StringComparison.OrdinalIgnoreCase))))
        {
            throw new RemoteException(StorageTexts.TheServerNamesNoSafeSignIn);
        }

        string accounts = named.TrimEnd('/');
        _accounts = (server, accounts);

        return accounts;
    }

    // Only to show who is signed in: the server is what checks the token.
    private static string EmailOf(string idToken)
    {
        try
        {
            using JsonDocument payload = JsonDocument.Parse(Base64Url.DecodeFromChars(idToken.Split('.')[1]));

            return payload.RootElement.GetProperty("email").GetString() ?? throw new RemoteException(MessageUnreadable);
        }
        catch (Exception exception) when (exception is IndexOutOfRangeException or FormatException or JsonException or KeyNotFoundException or InvalidOperationException)
        {
            throw new RemoteException(MessageUnreadable);
        }
    }

    private static string Normalize(string address)
    {
        if (!Uri.TryCreate(address.Trim(), UriKind.Absolute, out Uri? uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new RemoteException("The server address must start with http:// or https://.");
        }

        return uri.ToString().TrimEnd('/');
    }

    private Task<HttpResponseMessage> Send(HttpMethod method, string path, object? body) => Send(method, path, body, false);

    private Task<HttpResponseMessage> SendAccount(HttpMethod method, string path, object? body) => Send(method, path, body, true);

    private async Task<HttpResponseMessage> Send(HttpMethod method, string path, object? body, bool isAccount)
    {
        string? used = _accessToken ?? await Refresh(null).ConfigureAwait(false);
        HttpResponseMessage response = await Authorized(method, path, body, used, isAccount).ConfigureAwait(false);
        if (response.StatusCode != HttpStatusCode.Unauthorized) return response;

        response.Dispose();

        return await Authorized(method, path, body, await Refresh(used).ConfigureAwait(false), isAccount).ConfigureAwait(false);
    }

    private async Task<HttpResponseMessage> Authorized(HttpMethod method, string path, object? body, string? token, bool isAccount)
    {
        AccountData data = await SignedIn().ConfigureAwait(false);
        string address = isAccount ? await AccountsOf(data.Address).ConfigureAwait(false) : data.Address;

        return await Transmit(() => new(method, address + path)
        {
            Content = body is null ? null : JsonContent.Create(body, body.GetType()),
            Headers = { Authorization = new AuthenticationHeaderValue(StorageTexts.Bearer, token) }
        }).ConfigureAwait(false);
    }

    private async Task<string?> Refresh(string? stale)
    {
        await _refreshGate.WaitAsync().ConfigureAwait(false);
        try
        {
            if (_accessToken != stale) return _accessToken;

            AccountData data = await SignedIn().ConfigureAwait(false);
            string accounts = await AccountsOf(data.Address).ConfigureAwait(false);
            using HttpResponseMessage response = await Transmit(() => new(HttpMethod.Post, accounts + "/Auth/Refresh") { Content = JsonContent.Create(new RequestRefresh { RefreshToken = data.RefreshToken! }) }).ConfigureAwait(false);

            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.BadRequest)
            {
                await SignOut().ConfigureAwait(false);
                throw new RemoteException(MessageSignedOut);
            }

            ResponseAuthentication tokens = await ReadBody<ResponseAuthentication>(response).ConfigureAwait(false);
            await storage.Write((await SignedIn().ConfigureAwait(false)) with { RefreshToken = tokens.RefreshToken }).ConfigureAwait(false);

            return _accessToken = tokens.AccessToken;
        }
        finally
        {
            _refreshGate.Release();
        }
    }

    private async Task<AccountData> SignedIn()
    {
        return await storage.Read().ConfigureAwait(false) is { IsSignedIn: true } data ? data : throw new RemoteException(MessageSignedOut);
    }

    private async Task<HttpResponseMessage> Transmit(Func<HttpRequestMessage> create)
    {
        try
        {
            using HttpRequestMessage request = create();

            return await client.SendAsync(request).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException)
        {
            throw new RemoteException(MessageUnreachable);
        }
    }

    private static async Task<T> ReadBody<T>(HttpResponseMessage response)
    {
        await Ensure(response).ConfigureAwait(false);

        return await Parse<T>(response).ConfigureAwait(false);
    }

    private static async Task<T> Parse<T>(HttpResponseMessage response)
    {
        try
        {
            return await response.Content.ReadFromJsonAsync<T>().ConfigureAwait(false) ?? throw new RemoteException(MessageUnreadable);
        }
        catch (Exception exception) when (exception is JsonException or NotSupportedException)
        {
            throw new RemoteException(MessageUnreadable);
        }
    }

    // The server explains a refusal in the problem it sends: the fields that are wrong, or a title.
    private static async Task Ensure(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode) return;
        if (response.StatusCode == HttpStatusCode.TooManyRequests) throw new RemoteException("Too many tries. Wait a minute and try again.");

        string? message = null;
        try
        {
            using JsonDocument problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync().ConfigureAwait(false));
            if (problem.RootElement.TryGetProperty("errors", out JsonElement errors))
            {
                message = string.Join(" ", errors.EnumerateObject().SelectMany(x => x.Value.EnumerateArray()).Select(x => x.GetString()));
            }
            else if (problem.RootElement.TryGetProperty("title", out JsonElement title))
            {
                message = title.GetString();
            }
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException)
        {
            // Not a problem body: the status is all there is to say.
        }

        throw new RemoteException(message ?? $"The server answered {(int)response.StatusCode}.");
    }
}
