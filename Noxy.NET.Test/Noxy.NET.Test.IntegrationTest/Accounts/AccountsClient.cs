using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace Noxy.NET.Test.Accounts;

// What the tests do over and over: sign someone up or in at an app, and get a client that is them.
public static class AccountsClient
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    extension(AccountsApiFactory factory)
    {
        public async Task<(HttpClient Client, ResponseAuthentication Tokens)> SignUp(string app, string email, string? inviteCode = null)
        {
            HttpClient client = factory.CreateClient();
            using HttpResponseMessage response = await client.PostAsJsonAsync($"/apps/{app}/Auth/SignUp", SignUpRequest(email, inviteCode), Token);

            return (client, await client.Authorize(response));
        }

        public async Task<(HttpClient Client, ResponseAuthentication Tokens)> SignIn(string app, string email)
        {
            HttpClient client = factory.CreateClient();
            using HttpResponseMessage response = await client.PostAsJsonAsync($"/apps/{app}/Auth/SignIn", new RequestSignIn { Email = email, Password = AccountsApiFactory.Password }, Token);

            return (client, await client.Authorize(response));
        }

        /// <summary>The owner, signed in at the app; the first call for a factory creates the account.</summary>
        public async Task<HttpClient> Owner(string app)
        {
            bool isThere = await factory.Query(x => x.User.AnyAsync(u => u.Email == AccountsApiFactory.OwnerEmail, Token));

            return isThere ? (await factory.SignIn(app, AccountsApiFactory.OwnerEmail)).Client : (await factory.SignUp(app, AccountsApiFactory.OwnerEmail)).Client;
        }

        // The settings endpoint is tested on its own; here the mode is only what a test starts from.
        public async Task SetMode(string app, RegistrationModeEnum mode)
        {
            factory.CreateClient().Dispose();
            await factory.Query(x => x.App.Where(a => a.Key == app).ExecuteUpdateAsync(s => s.SetProperty(a => a.RegistrationMode, mode), Token));
        }
    }

    extension(HttpClient client)
    {
        public async Task<ResponseAccess> Access(string app)
        {
            return (await client.GetFromJsonAsync<ResponseAccess>($"/apps/{app}/Access", Token))!;
        }

        private async Task<ResponseAuthentication> Authorize(HttpResponseMessage response)
        {
            response.EnsureSuccessStatusCode();
            ResponseAuthentication tokens = (await response.Content.ReadFromJsonAsync<ResponseAuthentication>(Token))!;
            client.DefaultRequestHeaders.Authorization = new("Bearer", tokens.AccessToken);

            return tokens;
        }
    }

    public static RequestSignUp SignUpRequest(string email, string? inviteCode = null)
    {
        return new()
        {
            Email = email,
            Password = AccountsApiFactory.Password,
            InviteCode = inviteCode,
            SetupKey = email == AccountsApiFactory.OwnerEmail ? AccountsApiFactory.SetupKey : null
        };
    }

    // What the fake token service reads: only the payload of an ID token.
    public static RequestSignInGoogle GoogleRequest(string email)
    {
        string payload = System.Buffers.Text.Base64Url.EncodeToString(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new { email })));

        return new() { IdToken = $"header.{payload}.signature" };
    }

    public static async Task<string?> ErrorCode(HttpResponseMessage response)
    {
        using JsonDocument problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Token));

        return problem.RootElement.TryGetProperty("code", out JsonElement code) ? code.GetString() : null;
    }
}
