using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

namespace Noxy.NET.Shared.Client;

public class AccessService(HttpClient client, IAuthApiClient clientAuthApi, ISessionService serviceSession) : IAccessService
{
    public ResponseAccess? Current { get; private set; }

    public event Action? Changed;

    public async Task Refresh()
    {
        if (!serviceSession.IsSignedIn)
        {
            Set(null);
            return;
        }

        try
        {
            using HttpResponseMessage response = await Send(HttpMethod.Get, "/Access", null);
            if (response.StatusCode == HttpStatusCode.NotFound) Set(null);
            else if (response.IsSuccessStatusCode) Set(await response.Content.ReadFromJsonAsync<ResponseAccess>());
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException or JsonException or ServerAddressMissingException)
        {
            // Away: the app goes on with what it knew.
        }
    }

    public async Task Request()
    {
        await Post("/Access/Request", null);
    }

    public async Task Redeem(string code)
    {
        await Post("/Access/Redeem", new RequestRedeemCode { Code = code });
    }

    private async Task Post(string path, object? body)
    {
        using (HttpResponseMessage response = await Send(HttpMethod.Post, path, body))
        {
            if (!response.IsSuccessStatusCode) throw await response.ToApiException();
        }

        await Refresh();
    }

    private async Task<HttpResponseMessage> Send(HttpMethod method, string path, object? body)
    {
        string address = await clientAuthApi.GetAccountsAddress();
        string token = await serviceSession.GetAccessToken() ?? throw new ApiException(HttpStatusCode.Unauthorized, ClientTexts.SignedOut);

        using HttpRequestMessage request = new(method, address + path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null) request.Content = JsonContent.Create(body, body.GetType());

        return await client.SendAsync(request);
    }

    private void Set(ResponseAccess? access)
    {
        bool isSame = access?.HasAccess == Current?.HasAccess && access?.IsRequested == Current?.IsRequested && access?.Rights == Current?.Rights
                      && access?.IsAdministrator == Current?.IsAdministrator && access?.Email == Current?.Email;
        Current = access;
        if (!isSame) Changed?.Invoke();
    }
}
