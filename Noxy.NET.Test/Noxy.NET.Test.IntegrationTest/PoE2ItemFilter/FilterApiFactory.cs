using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Noxy.NET.Shared.Accounts;
using Noxy.NET.PoE2ItemFilter.API.Controllers;
using Noxy.NET.PoE2ItemFilter.ServerPersistence;

namespace Noxy.NET.Test.PoE2ItemFilter;

// A filter server of its own for one test class, with a database made by the real migrations.
public sealed class FilterApiFactory : WebApplicationFactory<LibraryController>
{
    public const string OwnerEmail = "server-owner@example.com";
    public const string SetupKey = "the-setup-key";
    public const string Password = "a-long-enough-password";

    private readonly string _directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
    private readonly Dictionary<string, string?> _settings;

    public FilterApiFactory(Dictionary<string, string?>? overrides = null)
    {
        Directory.CreateDirectory(_directory);
        string connectionString = $"Data Source={Path.Combine(_directory, "test.sqlite")}";

        _settings = new()
        {
            ["ConnectionStrings:Database"] = connectionString,
            ["Authentication:Secret"] = new('s', 48),
            ["Registration:AdministratorEmailList:0"] = OwnerEmail,
            ["Registration:SetupKey"] = SetupKey,
            ["RateLimiting:Auth:PermitLimit"] = "1000"
        };
        foreach ((string key, string? value) in overrides ?? []) _settings[key] = value;

        using ServerDataContext context = new(new DbContextOptionsBuilder<ServerDataContext>().UseSqlite(connectionString).Options);
        context.Database.Migrate();
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    // The owner of the server, signed in. Only the owner can register on a fresh server.
    public async Task<HttpClient> SignUpOwner()
    {
        return await SignUp(new() { Email = OwnerEmail, Password = Password, SetupKey = SetupKey });
    }

    // Another account, let in by an invite of the owner.
    public async Task<HttpClient> SignUpInvited(HttpClient owner, string email)
    {
        await SetMode(owner, RegistrationModeEnum.InviteOnly);
        using HttpResponseMessage response = await owner.PostAsJsonAsync("/invites", new RequestInviteCreate { Email = email, ExpiryMinutes = 60 }, Token);
        response.EnsureSuccessStatusCode();
        ResponseInviteCreated invite = (await response.Content.ReadFromJsonAsync<ResponseInviteCreated>(Token))!;

        return await SignUp(new() { Email = email, Password = Password, InviteCode = invite.Code });
    }

    public static async Task SetMode(HttpClient owner, RegistrationModeEnum mode)
    {
        using HttpResponseMessage response = await owner.PutAsJsonAsync("/registration-mode", new { mode = mode.ToString() }, Token);
        response.EnsureSuccessStatusCode();
    }

    private async Task<HttpClient> SignUp(RequestSignUp request)
    {
        HttpClient client = CreateClient();
        using HttpResponseMessage response = await client.PostAsJsonAsync("/Auth/SignUp", request, Token);
        response.EnsureSuccessStatusCode();
        ResponseAuthentication tokens = (await response.Content.ReadFromJsonAsync<ResponseAuthentication>(Token))!;
        client.DefaultRequestHeaders.Authorization = new("Bearer", tokens.AccessToken);

        return client;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(Environments.Development);
        builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(_settings));
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (!disposing) return;

        SqliteConnection.ClearAllPools();
        try
        {
            Directory.Delete(_directory, true);
        }
        catch (IOException)
        {
            // A temp folder that is still in use is not worth failing a test for.
        }
    }
}
