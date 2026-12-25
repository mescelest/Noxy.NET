using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Noxy.NET.IdleGame.API.Controllers;
using Noxy.NET.IdleGame.ServerPersistence;
using Noxy.NET.Shared.Server.LoginServer;
using Noxy.NET.Test.Accounts;

namespace Noxy.NET.Test.IdleGame;

// A game server of its own for one test class, with a database made by the real migrations and a clock the test moves.
public sealed class GameApiFactory : WebApplicationFactory<GameController>
{
    public const string Password = AccountsApiFactory.Password;
    public const string OwnerEmail = AccountsApiFactory.OwnerEmail;
    public const string App = AccountsApiFactory.IdleGame;

    private readonly string _directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
    private readonly Dictionary<string, string?> _settings;

    public GameApiFactory()
    {
        Directory.CreateDirectory(_directory);
        string connectionString = $"Data Source={Path.Combine(_directory, "test.sqlite")}";

        _settings = new()
        {
            ["ConnectionStrings:Database"] = connectionString,
            ["Accounts:Address"] = $"http://localhost/apps/{App}",
            ["Accounts:Secret"] = AccountsApiFactory.IdleGameSecret,
            ["Game:BuildingCycleSeconds"] = "10",
            ["Game:BuildingCycleGold"] = "1",
            ["Game:WorkerCycleSeconds"] = "10",
            ["Game:WorkerCycleGold"] = "1"
        };

        using ServerDataContext context = new(new DbContextOptionsBuilder<ServerDataContext>().UseSqlite(connectionString).Options);
        context.Database.Migrate();

        Accounts = AccountsApiFactory.On(Clock);
    }

    public FrozenTimeProvider Clock { get; } = new();

    public AccountsApiFactory Accounts { get; }

    public bool IsAccountsCut { get; set; }

    // A new account, signed in at the login server, talking to the game.
    public async Task<HttpClient> SignUp(string email = "player@example.com")
    {
        await Accounts.SetMode(App, RegistrationModeEnum.Open);
        (HttpClient signedUp, ResponseAuthentication tokens) = await Accounts.SignUp(App, email);
        signedUp.Dispose();
        HttpClient client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", tokens.AccessToken);

        return client;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(Environments.Development);
        builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(_settings));
        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<TimeProvider>(Clock);
            services.AddHttpClient(TokenChecker.ClientName).ConfigurePrimaryHttpMessageHandler(() => new SwitchHandler(() => IsAccountsCut) { InnerHandler = Accounts.Server.CreateHandler() });
        });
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
