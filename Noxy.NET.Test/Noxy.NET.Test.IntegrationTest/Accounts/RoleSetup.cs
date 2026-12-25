using Microsoft.EntityFrameworkCore;

namespace Noxy.NET.Test.Accounts;

// What a test starts from, written straight to the database; the endpoints that do the same are tested on their own.
public static class RoleSetup
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    extension(HttpClient client)
    {
        public async Task<ResponseInviteCreated> Invite(string app, string email)
        {
            using HttpResponseMessage response = await client.PostAsJsonAsync($"/apps/{app}/Invites", new RequestInviteCreate { Email = email, ExpiryMinutes = 60 }, Token);
            response.EnsureSuccessStatusCode();

            return (await response.Content.ReadFromJsonAsync<ResponseInviteCreated>(Token))!;
        }
    }

    extension(AccountsApiFactory factory)
    {
        public async Task GiveRole(string app, string email, AppRightEnum rights)
        {
            await factory.Query(async context =>
            {
                var role = context.Role.Add(new() { AppKey = app, Name = $"Rights {(int)rights}", Rights = rights }).Entity;
                var membership = await context.Membership.SingleAsync(x => x.AppKey == app && x.User!.Email == email, Token);
                membership.RoleID = role.ID;

                return await context.SaveChangesAsync(Token);
            });
        }

        public async Task TakeRole(string app, string email)
        {
            await factory.Query(x => x.Membership.Where(m => m.AppKey == app && m.User!.Email == email).ExecuteUpdateAsync(s => s.SetProperty(m => m.RoleID, (Guid?)null), Token));
        }
    }
}
