using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Noxy.NET.Shared.Accounts;
using Noxy.NET.MediaPlayer.API.Configurations;
using Noxy.NET.MediaPlayer.Application.Configurations;
using Noxy.NET.MediaPlayer.Persistence;
using Noxy.NET.MediaPlayer.Persistence.Tables.Authentication;
using Noxy.NET.Shared.Server.Configurations;

namespace Noxy.NET.Test.MediaPlayer.Fixtures;

public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public const string OwnerEmail = "server-owner@example.com";
    public const string SetupKey = "the-setup-key";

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
            [ConfigurationPath.Combine(ConfigJwt.SectionName, nameof(ConfigJwt.Secret))] = new('s', 48),
            [ConfigurationPath.Combine(ConfigStorage.SectionName, nameof(ConfigStorage.RootPath))] = StorageRoot,
            [ConfigurationPath.Combine(ConfigStorage.SectionName, nameof(ConfigStorage.MaxSizeBytes))] = "100000",
            [ConfigurationPath.Combine(ConfigUpload.SectionName, nameof(ConfigUpload.PollSeconds))] = "3600",

            // The server has an owner (otherwise it stays closed) and is open, so tests can sign accounts up as they always did. A test of the gate changes the mode.
            [ConfigurationPath.Combine(ConfigRegistration.SectionName, nameof(ConfigRegistration.AdministratorEmailList), "0")] = OwnerEmail,
            [ConfigurationPath.Combine(ConfigRegistration.SectionName, nameof(ConfigRegistration.SetupKey))] = SetupKey
        };
        foreach ((string key, string? value) in overrides ?? [])
        {
            _settings[key] = value;
        }

        // The schema comes from the real migrations, and exists before the host (and its worker) starts.
        DbContextOptions<DataContext> options = new DbContextOptionsBuilder<DataContext>().UseSqlite(connectionString).Options;
        using DataContext context = new(options);
        context.Database.Migrate();
        context.ServerSetting.Add(new() { ID = TableServerSetting.SingleID, TimeCreated = DateTime.UtcNow, RegistrationMode = RegistrationModeEnum.Open });
        context.SaveChanges();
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
        if (_replaceServices is not null) builder.ConfigureTestServices(_replaceServices);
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
