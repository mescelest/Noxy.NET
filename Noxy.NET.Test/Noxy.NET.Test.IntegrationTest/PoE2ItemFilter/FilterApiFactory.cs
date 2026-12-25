using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Noxy.NET.PoE2ItemFilter.API.Controllers;
using Noxy.NET.PoE2ItemFilter.ServerPersistence;
using Noxy.NET.Shared.Server.LoginServer;
using Noxy.NET.Test.Accounts;

namespace Noxy.NET.Test.PoE2ItemFilter;

// A filter server and its login server for one test class, with databases made by the real migrations.
public sealed class FilterApiFactory : WebApplicationFactory<LibraryController>
{
    public const string App = "magpie";
    public const string Password = AccountsApiFactory.Password;

    public static readonly string Secret = new('f', 40);

    private readonly string _directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
    private readonly Dictionary<string, string?> _settings;

    public FilterApiFactory(Dictionary<string, string?>? overrides = null)
    {
        Directory.CreateDirectory(_directory);
        string connectionString = $"Data Source={Path.Combine(_directory, "test.sqlite")}";

        _settings = new()
        {
            ["ConnectionStrings:Database"] = connectionString,
            ["Accounts:Address"] = $"http://localhost/apps/{App}",
            ["Accounts:Secret"] = Secret
        };
        foreach ((string key, string? value) in overrides ?? []) _settings[key] = value;

        using ServerDataContext context = new(new DbContextOptionsBuilder<ServerDataContext>().UseSqlite(connectionString).Options);
        context.Database.Migrate();

        Accounts = new(new()
        {
            ["Apps:2:Key"] = App,
            ["Apps:2:Name"] = "Magpie",
            ["Apps:2:Secret"] = Secret,
            ["Apps:2:Address"] = "https://magpie.example.com"
        });
    }

    public AccountsApiFactory Accounts { get; }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    // What the app talks to: both servers are "localhost" here.
    public HttpClient CreateAppClient()
    {
        return new(new RoutingHandler(Server.CreateHandler(), Accounts.Server.CreateHandler()));
    }

    // A new account, signed in at the login server, talking to the filter server.
    public async Task<HttpClient> SignUp(string email = "owner@example.com")
    {
        await Accounts.SetMode(App, RegistrationModeEnum.Open);
        (HttpClient signedUp, ResponseAuthentication tokens) = await Accounts.SignUp(App, email);
        signedUp.Dispose();
        HttpClient client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", tokens.AccessToken);

        return client;
    }

    public Task<Guid> UserID(string email)
    {
        return Accounts.Query(x => x.User.Where(u => u.Email == email).Select(u => u.ID).SingleAsync(Token));
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(Environments.Development);
        builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(_settings));
        builder.ConfigureTestServices(services => services.AddHttpClient(TokenChecker.ClientName).ConfigurePrimaryHttpMessageHandler(() => Accounts.Server.CreateHandler()));
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (!disposing) return;

        Accounts.Dispose();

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
