using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.MediaPlayer.AndroidApp.Services;

// The system browser (a Custom Tab) with PKCE; Google sends it back to the app by the package-name scheme.
public class GoogleSignInService(IHttpClientFactory factoryHttpClient) : IGoogleSignInService
{
    private const int StateByteCount = 32;
    private const string ResponseTypeCode = "code";
    private const string CodeKey = "code";
    private const string ErrorKey = "error";
    private const string StateKey = "state";
    private const string GrantTypeAuthorizationCode = "authorization_code";
    private const string IdTokenProperty = "id_token";
    private const string RedirectUri = $"{AppConstants.RedirectScheme}:{AppConstants.RedirectPath}";

    public async Task<string?> GetIdToken(CancellationToken cancellationToken)
    {
        PkceChallenge pkce = PkceChallenge.Create();
        string state = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(StateByteCount));

        WebAuthenticatorResult result;
        try
        {
            result = await WebAuthenticator.Default.AuthenticateAsync(new WebAuthenticatorOptions { Url = BuildAuthorizationUri(pkce, state), CallbackUrl = new(RedirectUri) }, cancellationToken);
        }
        catch (TaskCanceledException)
        {
            // The user closed the browser tab.
            return null;
        }

        if (result.Properties.ContainsKey(ErrorKey)) return null;
        if (!result.Properties.TryGetValue(CodeKey, out string? code)) return null;

        string returnedState = result.Properties.GetValueOrDefault(StateKey) ?? string.Empty;
        if (!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(returnedState), Encoding.UTF8.GetBytes(state)))
        {
            throw new InvalidOperationException("The Google sign-in response did not belong to this sign-in.");
        }

        return await ExchangeCode(code, pkce.Verifier, cancellationToken);
    }

    private static Uri BuildAuthorizationUri(PkceChallenge pkce, string state)
    {
        Dictionary<string, string> parameterMap = new()
        {
            ["client_id"] = AppConstants.AndroidClientId,
            ["redirect_uri"] = RedirectUri,
            ["response_type"] = ResponseTypeCode,
            ["scope"] = AppConstants.Scope,
            ["code_challenge"] = pkce.Challenge,
            ["code_challenge_method"] = PkceChallenge.Method,
            [StateKey] = state
        };

        return new($"{AppConstants.AuthorizationEndpoint}?{string.Join("&", parameterMap.Select(x => $"{x.Key}={Uri.EscapeDataString(x.Value)}"))}");
    }

    private async Task<string?> ExchangeCode(string code, string verifier, CancellationToken cancellationToken)
    {
        Dictionary<string, string> fieldMap = new()
        {
            ["code"] = code,
            ["client_id"] = AppConstants.AndroidClientId,
            ["code_verifier"] = verifier,
            ["grant_type"] = GrantTypeAuthorizationCode,
            ["redirect_uri"] = RedirectUri
        };

        try
        {
            using HttpClient client = factoryHttpClient.CreateClient();
            using FormUrlEncodedContent body = new(fieldMap);
            using HttpResponseMessage response = await client.PostAsync(AppConstants.TokenEndpoint, body, cancellationToken);
            if (!response.IsSuccessStatusCode) return null;

            await using Stream stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using JsonDocument document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

            return document.RootElement.TryGetProperty(IdTokenProperty, out JsonElement element) && element.ValueKind == JsonValueKind.String ? element.GetString() : null;
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException)
        {
            return null;
        }
    }
}
