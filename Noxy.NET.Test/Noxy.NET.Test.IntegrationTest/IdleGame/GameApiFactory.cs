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

namespace Noxy.NET.Test.IdleGame;

// A game server of its own for one test class, with a database made by the real migrations and a clock the test moves.
public sealed class GameApiFactory : WebApplicationFactory<GameController>
{
    public const string Password = "a-long-enough-password";
    public const string OwnerEmail = "server-owner@example.com";
    public const string SetupKey = "the-setup-key";

    private readonly string _directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
    private readonly Dictionary<string, string?> _settings;

    public GameApiFactory()
    {
        Directory.CreateDirectory(_directory);
        string connectionString = $"Data Source={Path.Combine(_directory, "test.sqlite")}";

        _settings = new()
        {
            ["ConnectionStrings:Database"] = connectionString,
            ["Authentication:Secret"] = new('s', 48),
            ["Registration:Mode"] = "Open",
            ["Registration:AdministratorEmailList:0"] = OwnerEmail,
            ["Registration:SetupKey"] = SetupKey,
            ["RateLimiting:Auth:PermitLimit"] = "1000",
            ["Game:BuildingCycleSeconds"] = "10",
            ["Game:BuildingCycleGold"] = "1",
            ["Game:WorkerCycleSeconds"] = "10",
            ["Game:WorkerCycleGold"] = "1"
        };

        using ServerDataContext context = new(new DbContextOptionsBuilder<ServerDataContext>().UseSqlite(connectionString).Options);
        context.Database.Migrate();
    }

    public FrozenTimeProvider Clock { get; } = new();

    // A new account, signed in.
    public async Task<HttpClient> SignUp(string email = "player@example.com")
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        HttpClient client = CreateClient();
        using HttpResponseMessage response = await client.PostAsJsonAsync("/Auth/SignUp", new RequestSignUp { Email = email, Password = Password }, token);
        response.EnsureSuccessStatusCode();
        ResponseAuthentication tokens = (await response.Content.ReadFromJsonAsync<ResponseAuthentication>(token))!;
        client.DefaultRequestHeaders.Authorization = new("Bearer", tokens.AccessToken);

        return client;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(Environments.Development);
        builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(_settings));
        builder.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(Clock).AddSingleton<IGoogleTokenService, FakeGoogleTokenService>());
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
