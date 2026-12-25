using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Noxy.NET.Shared.Server.LoginServer;

/// <summary>Asks the login server about a token and remembers the answer for a short while.</summary>
public class TokenChecker(IHttpClientFactory factoryHttpClient, IOptions<ConfigLoginServer> config, IServiceProvider services, TimeProvider time, ILogger<TokenChecker> logger)
{
    public const string ClientName = "LoginServer";

    public static readonly TimeSpan Memory = TimeSpan.FromSeconds(30);

    // Anyone can send a made-up token, so what is remembered is bounded.
    private const int MemoryLimit = 10_000;

    private readonly ConcurrentDictionary<string, (DateTimeOffset Until, ResponseTokenCheck Answer)> _answers = new();

    /// <summary>Null when the login server cannot be asked and nothing is remembered.</summary>
    public async Task<ResponseTokenCheck?> Check(string token, CancellationToken cancellationToken)
    {
        string key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
        DateTimeOffset now = time.GetUtcNow();
        if (_answers.TryGetValue(key, out (DateTimeOffset Until, ResponseTokenCheck Answer) known) && now < known.Until) return known.Answer;

        ResponseTokenCheck? answer = await Ask("Token", token, cancellationToken);
        if (answer is null) return null;

        // Before it is remembered: a store that fails is tried again at the next request.
        if (answer is { IsValid: true, HasAccess: true } && services.GetService(typeof(IPersonStore)) is IPersonStore store)
        {
            await store.Remember(answer.UserID, answer.Email, cancellationToken);
        }

        if (_answers.Count >= MemoryLimit) Forget(now);
        // Counted from when it was asked, so the answer is never older than the memory.
        _answers[key] = (now + Memory, answer);

        return answer;
    }

    /// <summary>Whether the person still has a way in. Not remembered; null when the login server cannot be asked.</summary>
    public Task<ResponseTokenCheck?> CheckUser(Guid userID, CancellationToken cancellationToken)
    {
        return Ask($"Token/{userID}", null, cancellationToken);
    }

    private void Forget(DateTimeOffset now)
    {
        foreach (KeyValuePair<string, (DateTimeOffset Until, ResponseTokenCheck Answer)> pair in _answers)
        {
            if (pair.Value.Until <= now) _answers.TryRemove(pair.Key, out _);
        }

        if (_answers.Count >= MemoryLimit) _answers.Clear();
    }

    private async Task<ResponseTokenCheck?> Ask(string path, string? token, CancellationToken cancellationToken)
    {
        try
        {
            using HttpRequestMessage request = new(HttpMethod.Get, $"{config.Value.Address.TrimEnd('/')}/{path}");
            if (token is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            request.Headers.Add(AccountApiConstants.HeaderAppSecret, config.Value.Secret);

            using HttpResponseMessage response = await factoryHttpClient.CreateClient(ClientName).SendAsync(request, cancellationToken);
            if (response.IsSuccessStatusCode) return await response.Content.ReadFromJsonAsync<ResponseTokenCheck>(cancellationToken);

            logger.LogError("The login server answered {Status} to a check. Is Accounts:Secret the one it has for this service?", (int)response.StatusCode);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException or NotSupportedException or FormatException && !cancellationToken.IsCancellationRequested)
        {
            logger.LogError(exception, "The login server could not be asked.");
        }

        return null;
    }
}
