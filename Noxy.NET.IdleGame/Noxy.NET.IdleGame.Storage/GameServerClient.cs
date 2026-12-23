using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Noxy.NET.IdleGame.Contract;
using Noxy.NET.Shared.Client;

namespace Noxy.NET.IdleGame.Storage;

// The game's calls over HTTP, signed in by the shared session.
public class GameServerClient(HttpClient client, ISessionService session, IServerAddressStorage storageAddress) : IGameServer
{
    private const string MessageUnreachable = "The server could not be reached.";
    private const string MessageSignedOut = "You are signed out. Sign in again.";
    private const string MessageUnreadable = "The server sent an answer the app could not read.";

    public Task<GameView> Read() => Ask(HttpMethod.Get, "/game", null);

    public Task<GameView> Upgrade(Guid buildingID) => Ask(HttpMethod.Post, $"/game/buildings/{buildingID}/upgrade", null);

    public Task<GameView> Assign(Guid workerID, Guid buildingID) => Ask(HttpMethod.Post, $"/game/workers/{workerID}/assign", new RequestWorkerAssign(buildingID));

    private async Task<GameView> Ask(HttpMethod method, string path, object? body)
    {
        string token = await Token(false).ConfigureAwait(false);
        HttpResponseMessage response = await Authorized(method, path, body, token).ConfigureAwait(false);
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            response.Dispose();
            response = await Authorized(method, path, body, await Token(true).ConfigureAwait(false)).ConfigureAwait(false);
        }

        using (response)
        {
            return await ReadBody<GameView>(response).ConfigureAwait(false);
        }
    }

    // The session refreshes when the token is about to run out, or here when there is none or the server turned it down.
    private async Task<string> Token(bool isRefused)
    {
        try
        {
            if (!isRefused && await session.GetAccessToken().ConfigureAwait(false) is { } current) return current;
            if (await session.Refresh().ConfigureAwait(false) && await session.GetAccessToken().ConfigureAwait(false) is { } renewed) return renewed;
        }
        catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException or ServerAddressMissingException)
        {
            throw new RemoteException(MessageUnreachable, true);
        }
        catch (ApiException exception)
        {
            throw new RemoteException(exception.Title, false);
        }
        catch (Exception exception) when (exception is JsonException or NotSupportedException)
        {
            throw new RemoteException(MessageUnreadable, false);
        }

        throw new RemoteException(MessageSignedOut, false);
    }

    private async Task<HttpResponseMessage> Authorized(HttpMethod method, string path, object? body, string token)
    {
        string address = await storageAddress.GetAddress().ConfigureAwait(false) ?? throw new RemoteException(MessageUnreachable, true);

        return await Transmit(() => new(method, address + path)
        {
            Content = body is null ? null : JsonContent.Create(body, body.GetType()),
            Headers = { Authorization = new AuthenticationHeaderValue("Bearer", token) }
        }).ConfigureAwait(false);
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
            throw new RemoteException(MessageUnreachable, true);
        }
    }

    private static async Task<T> ReadBody<T>(HttpResponseMessage response)
    {
        await Ensure(response).ConfigureAwait(false);

        try
        {
            return await response.Content.ReadFromJsonAsync<T>().ConfigureAwait(false) ?? throw new RemoteException(MessageUnreadable, false);
        }
        catch (Exception exception) when (exception is JsonException or NotSupportedException)
        {
            throw new RemoteException(MessageUnreadable, false);
        }
    }

    // The server explains a refusal in the problem it sends: a code of the game's, the fields that are wrong, or a title.
    private static async Task Ensure(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode) return;
        if (response.StatusCode == HttpStatusCode.TooManyRequests) throw new RemoteException("Too many tries. Wait a minute and try again.", false);

        string? message = null;
        try
        {
            using JsonDocument problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync().ConfigureAwait(false));
            if (problem.RootElement.TryGetProperty("code", out JsonElement code) && Enum.TryParse(code.GetString(), out GameRefusalEnum refusal))
            {
                message = Describe(refusal);
            }
            else if (problem.RootElement.TryGetProperty("errors", out JsonElement errors))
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

        throw new RemoteException(message ?? $"The server answered {(int)response.StatusCode}.", false);
    }

    private static string Describe(GameRefusalEnum refusal)
    {
        return refusal switch
        {
            GameRefusalEnum.NotFound => "That is no longer there.",
            GameRefusalEnum.MaximumReached => "It is already at the highest level.",
            GameRefusalEnum.NoSuchSlot => "There is no free slot.",
            _ => throw new ArgumentOutOfRangeException(nameof(refusal), refusal, null)
        };
    }
}
