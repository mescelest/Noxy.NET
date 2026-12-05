using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Noxy.NET.MediaPlayer.Application.Requests.Authentication;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Responses.Admin;
using Noxy.NET.MediaPlayer.Domain.Responses.Authentication;
using Noxy.NET.MediaPlayer.Presentation.Exceptions;
using Noxy.NET.MediaPlayer.Presentation.Extensions;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Stores;

namespace Noxy.NET.MediaPlayer.Presentation.Services;

public class AuthApiClient(HttpClient client, IServerAddressStorage storageServerAddress) : IAuthApiClient
{
    private const string SignUpPath = "/Auth/SignUp";
    private const string SignInPath = "/Auth/SignIn";
    private const string GooglePath = "/Auth/Google";
    private const string RefreshPath = "/Auth/Refresh";
    private const string RegistrationModePath = "/Auth/RegistrationMode";
    private const string StatusPath = "/Auth/Status";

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
        return await Post(GooglePath, new RequestSignInGoogle { IdToken = idToken, InviteCode = inviteCode });
    }

    public async Task<ResponseAuthentication> Refresh(string refreshToken)
    {
        return await Post(RefreshPath, new RequestRefresh { RefreshToken = refreshToken });
    }

    public async Task<RegistrationModeEnum> GetRegistrationMode()
    {
        string address = await storageServerAddress.GetAddress() ?? throw new ServerAddressMissingException();

        using HttpResponseMessage response = await client.GetAsync($"{address}{RegistrationModePath}");
        if (!response.IsSuccessStatusCode) throw await response.ToApiException();

        return (await response.Content.ReadFromJsonAsync<ResponseRegistrationMode>() ?? throw new ApiException(HttpStatusCode.BadGateway, "The server sent an answer the app cannot read.")).Mode;
    }

    public async Task<bool> Probe(string address, CancellationToken cancellationToken = default)
    {
        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(PresentationConstants.ProbeTimeoutSeconds));

        try
        {
            using HttpResponseMessage response = await client.GetAsync($"{address}{StatusPath}", timeout.Token);
            if (!response.IsSuccessStatusCode) return false;

            ResponseServerStatus? status = await response.Content.ReadFromJsonAsync<ResponseServerStatus>(timeout.Token);

            return status?.Name == ResponseServerStatus.Identity;
        }
        catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException or JsonException or NotSupportedException)
        {
            return false;
        }
    }

    // The address is read for every call, so a changed address applies to the next one. No bearer token is sent.
    private async Task<ResponseAuthentication> Post<TRequest>(string path, TRequest request)
    {
        string address = await storageServerAddress.GetAddress() ?? throw new ServerAddressMissingException();

        using HttpResponseMessage response = await client.PostAsJsonAsync($"{address}{path}", request);
        if (!response.IsSuccessStatusCode) throw await response.ToApiException();

        return await response.Content.ReadFromJsonAsync<ResponseAuthentication>() ?? throw new ApiException(HttpStatusCode.BadGateway, "The server sent an answer the app cannot read.");
    }
}
