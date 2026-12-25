using Microsoft.EntityFrameworkCore;

namespace Noxy.NET.Test.Accounts;

public static class ManagementClient
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    extension(AccountsApiFactory factory)
    {
        public Task<Guid> UserID(string email)
        {
            return factory.Query(x => x.User.Where(u => u.Email == email).Select(u => u.ID).SingleAsync(Token));
        }

        public Task<Guid> RoleID(string app, string name)
        {
            return factory.Query(x => x.Role.Where(r => r.AppKey == app && r.Name == name).Select(r => r.ID).SingleAsync(Token));
        }
    }

    extension(HttpClient client)
    {
        public async Task<List<ResponseAppUser>> Users(string app)
        {
            return (await client.GetFromJsonAsync<List<ResponseAppUser>>($"/apps/{app}/Users", Token))!;
        }

        public Task<HttpResponseMessage> PutRole(string app, Guid userID, Guid? roleID)
        {
            return client.PutAsJsonAsync($"/apps/{app}/Users/{userID}/Role", new RequestRoleAssign { RoleID = roleID }, Token);
        }
    }
}
