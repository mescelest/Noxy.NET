using System.Net.Http.Headers;

namespace Noxy.NET.Accounts.Presentation.Services;

/// <summary>The calls of one tab. A refusal throws ApiException with the server's words.</summary>
public class AdminClient(HttpClient client, string address, ISessionService session)
{
    public Task<ResponseAccess> GetAccess() => Get<ResponseAccess>("/Access");

    public Task<List<ResponseAppUser>> GetUsers() => Get<List<ResponseAppUser>>("/Users");
    public Task AddUser(string email, Guid roleID) => Send(HttpMethod.Post, "/Users", new RequestUserAdd { Email = email, RoleID = roleID });
    public Task SetRole(Guid userID, Guid? roleID) => Send(HttpMethod.Put, $"/Users/{userID}/Role", new RequestRoleAssign { RoleID = roleID });
    public Task DeleteData(Guid userID) => Send(HttpMethod.Delete, $"/Users/{userID}/Data");

    public Task<List<ResponseAccessRequest>> GetRequests() => Get<List<ResponseAccessRequest>>("/Requests");
    public Task Approve(Guid userID, Guid roleID) => Send(HttpMethod.Post, $"/Requests/{userID}/Approve", new RequestRoleAssign { RoleID = roleID });
    public Task Dismiss(Guid userID) => Send(HttpMethod.Delete, $"/Requests/{userID}");

    public Task<List<ResponseAppRole>> GetRoles() => Get<List<ResponseAppRole>>("/Roles");
    public Task CreateRole(string name, AppRightEnum rights) => Send(HttpMethod.Post, "/Roles", new RequestAppRoleSave { Name = name, Rights = (int)rights });
    public Task UpdateRole(Guid roleID, string name, AppRightEnum rights) => Send(HttpMethod.Put, $"/Roles/{roleID}", new RequestAppRoleSave { Name = name, Rights = (int)rights });
    public Task DeleteRole(Guid roleID) => Send(HttpMethod.Delete, $"/Roles/{roleID}");

    public Task<ResponseAppSettings> GetSettings() => Get<ResponseAppSettings>("/Settings");
    public Task SaveSettings(RegistrationModeEnum mode, Guid defaultRoleID) => Send(HttpMethod.Put, "/Settings", new RequestAppSettings { Mode = mode, DefaultRoleID = defaultRoleID });

    public Task<List<ResponseAccount>> GetAccounts() => Get<List<ResponseAccount>>("/Accounts");
    public Task Ban(Guid accountID) => Send(HttpMethod.Post, $"/Accounts/{accountID}/Ban");
    public Task Unban(Guid accountID) => Send(HttpMethod.Post, $"/Accounts/{accountID}/Unban");
    public Task DeleteAccount(Guid accountID) => Send(HttpMethod.Delete, $"/Accounts/{accountID}");

    private async Task<T> Get<T>(string path)
    {
        using HttpResponseMessage response = await Request(HttpMethod.Get, path, null);

        return await response.Content.ReadFromJsonAsync<T>() ?? throw new ApiException(HttpStatusCode.BadGateway, "The server sent an answer the app cannot read.");
    }

    private async Task Send(HttpMethod method, string path, object? body = null)
    {
        using HttpResponseMessage response = await Request(method, path, body);
    }

    private async Task<HttpResponseMessage> Request(HttpMethod method, string path, object? body)
    {
        HttpResponseMessage response = await Once(method, path, body);

        // A token the server no longer takes is refreshed once; a session that has ended signs the tab out.
        if (response.StatusCode == HttpStatusCode.Unauthorized && await session.Refresh())
        {
            response.Dispose();
            response = await Once(method, path, body);
        }

        if (response.IsSuccessStatusCode) return response;

        using (response) throw await response.ToApiException();
    }

    private async Task<HttpResponseMessage> Once(HttpMethod method, string path, object? body)
    {
        string token = await session.GetAccessToken() ?? throw new ApiException(HttpStatusCode.Unauthorized, "You are signed out.");

        using HttpRequestMessage request = new(method, address + path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null) request.Content = JsonContent.Create(body, body.GetType());

        return await client.SendAsync(request);
    }
}
