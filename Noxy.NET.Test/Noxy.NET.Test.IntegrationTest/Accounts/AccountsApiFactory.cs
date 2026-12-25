using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Noxy.NET.Accounts.ServerPersistence;
using FakeGoogleTokenService = Noxy.NET.Test.IdleGame.FakeGoogleTokenService;
using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.Accounts;

// A login server of its own for one test, with a database made at start by the real migrations.
public sealed class AccountsApiFactory : WebApplicationFactory<Noxy.NET.Accounts.API.Controllers.AuthController>
{
    public const string Password = "a-long-enough-password";
    public const string OwnerEmail = "server-owner@example.com";
    public const string SetupKey = "the-setup-key";
    public const string MediaPlayer = "mediaplayer";
    public const string IdleGame = "idlegame";

    public static readonly string MediaPlayerSecret = new('m', 40);
    public static readonly string IdleGameSecret = new('i', 40);

    private readonly string _directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
    private readonly Dictionary<string, string?> _settings;

    private TimeProvider? _time;

    /// <summary>A login server on a test's own clock.</summary>
    public static AccountsApiFactory On(TimeProvider time, Dictionary<string, string?>? overrides = null)
    {
        return new(overrides) { _time = time };
    }

    public AccountsApiFactory(Dictionary<string, string?>? overrides = null)
    {
        Directory.CreateDirectory(_directory);

        _settings = new()
        {
            ["ConnectionStrings:Database"] = $"Data Source={Path.Combine(_directory, "test.sqlite")}",
            ["Authentication:Secret"] = new('s', 48),
            ["Registration:AdministratorEmailList:0"] = OwnerEmail,
            ["Registration:SetupKey"] = SetupKey,
            ["RateLimiting:Auth:PermitLimit"] = "1000",
            ["Apps:0:Key"] = MediaPlayer,
            ["Apps:0:Name"] = "Noxy Music",
            ["Apps:0:Secret"] = MediaPlayerSecret,
            ["Apps:0:Address"] = "https://music.example.com",
            ["Apps:1:Key"] = IdleGame,
            ["Apps:1:Name"] = "Noxy Idle",
            ["Apps:1:Secret"] = IdleGameSecret,
            ["Apps:1:Address"] = "https://idle.example.com"
        };

        foreach ((string key, string? value) in overrides ?? []) _settings[key] = value;
    }

    public FakeMailSender Mail { get; } = new() { Outcome = MailOutcomeEnum.Sent };

    public FakeAppServer Apps { get; } = new();

    public async Task<T> Query<T>(Func<AccountsContext, Task<T>> query)
    {
        await using AccountsContext context = await Services.GetRequiredService<IDbContextFactory<AccountsContext>>().CreateDbContextAsync();

        return await query(context);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(Environments.Development);
        builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(_settings));
        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<IMailSender>(Mail);
            services.AddSingleton<IGoogleTokenService, FakeGoogleTokenService>();
            services.AddHttpClient("AppData").ConfigurePrimaryHttpMessageHandler(() => Apps);
            if (_time is not null) services.AddSingleton(_time);
        });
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
