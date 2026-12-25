namespace Noxy.NET.Test.Accounts;

// Asks as a service does.
public static class TokenCheckClient
{
    extension(AccountsApiFactory factory)
    {
        public async Task<HttpResponseMessage> AskAbout(string app, string? secret, string token)
        {
            using HttpRequestMessage request = new(HttpMethod.Get, $"/apps/{app}/Token");
            if (secret is not null) request.Headers.Add("X-App-Secret", secret);
            request.Headers.Authorization = new("Bearer", token);

            return await factory.CreateClient().SendAsync(request, TestContext.Current.CancellationToken);
        }

        public async Task<HttpResponseMessage> AskAboutUser(string app, string secret, Guid userID)
        {
            using HttpRequestMessage request = new(HttpMethod.Get, $"/apps/{app}/Token/{userID}");
            request.Headers.Add("X-App-Secret", secret);

            return await factory.CreateClient().SendAsync(request, TestContext.Current.CancellationToken);
        }

        public async Task<ResponseTokenCheck> CheckUser(string app, string secret, Guid userID)
        {
            using HttpResponseMessage response = await factory.AskAboutUser(app, secret, userID);
            response.EnsureSuccessStatusCode();

            return (await response.Content.ReadFromJsonAsync<ResponseTokenCheck>(TestContext.Current.CancellationToken))!;
        }

        public async Task<ResponseTokenCheck> Check(string app, string secret, string token)
        {
            using HttpResponseMessage response = await factory.AskAbout(app, secret, token);
            response.EnsureSuccessStatusCode();

            return (await response.Content.ReadFromJsonAsync<ResponseTokenCheck>(TestContext.Current.CancellationToken))!;
        }
    }
}
