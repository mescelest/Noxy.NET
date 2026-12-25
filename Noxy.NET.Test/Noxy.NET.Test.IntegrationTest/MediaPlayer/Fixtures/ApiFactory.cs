using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Noxy.NET.MediaPlayer.API.Configurations;
using Noxy.NET.MediaPlayer.Application.Configurations;
using Noxy.NET.MediaPlayer.Persistence;
using Noxy.NET.Shared.Server.LoginServer;
using Noxy.NET.Test.Accounts;

namespace Noxy.NET.Test.MediaPlayer.Fixtures;

public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public const string OwnerEmail = AccountsApiFactory.OwnerEmail;
    public const string App = AccountsApiFactory.MediaPlayer;

    private readonly string _directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
    private readonly Dictionary<string, string?> _settings;

    private readonly Action<IServiceCollection>? _replaceServices;

    public ApiFactory(Dictionary<string, string?>? overrides = null, Action<IServiceCollection>? replaceServices = null)
    {
        _replaceServices = replaceServices;
        Directory.CreateDirectory(_directory);
        string connectionString = $"Data Source={Path.Combine(_directory, "test.sqlite")}";

        _settings = new()
        {
            [ConfigurationPath.Combine(ConfigConnectionString.SectionName, nameof(ConfigConnectionString.Database))] = connectionString,
            ["Accounts:Address"] = $"http://localhost/apps/{App}",
            ["Accounts:Secret"] = AccountsApiFactory.MediaPlayerSecret,
            [ConfigurationPath.Combine(ConfigStorage.SectionName, nameof(ConfigStorage.RootPath))] = StorageRoot,
            [ConfigurationPath.Combine(ConfigStorage.SectionName, nameof(ConfigStorage.MaxSizeBytes))] = "100000",
            [ConfigurationPath.Combine(ConfigUpload.SectionName, nameof(ConfigUpload.PollSeconds))] = "3600"
        };
        foreach ((string key, string? value) in overrides ?? [])
        {
            _settings[key] = value;
        }

        // The schema comes from the real migrations, and exists before the host (and its worker) starts.
        DbContextOptions<DataContext> options = new DbContextOptionsBuilder<DataContext>().UseSqlite(connectionString).Options;
        using DataContext context = new(options);
        context.Database.Migrate();

        // Open, so tests can sign accounts up as they like.
        Accounts.SetMode(App, RegistrationModeEnum.Open).GetAwaiter().GetResult();
    }

    public AccountsApiFactory Accounts { get; } = new();

    // What an app talks to: both servers are "localhost" here.
    public HttpMessageHandler CreateAppHandler()
    {
        return new RoutingHandler(Server.CreateHandler(), Accounts.Server.CreateHandler());
    }

    // The folder names the host runs with: the tests set none of them, so they are the defaults.
    private static readonly ConfigStorage Defaults = new();

    public string StorageRoot => Path.Combine(_directory, "media");
    public string LibraryFolder => Path.Combine(StorageRoot, Defaults.LibraryFolderName);
    public string StagingFolder => Path.Combine(StorageRoot, Defaults.StagingFolderName);
    public string TemporaryFolder => Path.Combine(StorageRoot, Defaults.TemporaryFolderName);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(Environments.Development);
        builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(_settings));
        builder.ConfigureTestServices(services =>
        {
            services.AddHttpClient(TokenChecker.ClientName).ConfigurePrimaryHttpMessageHandler(() => Accounts.Server.CreateHandler());
            _replaceServices?.Invoke(services);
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
