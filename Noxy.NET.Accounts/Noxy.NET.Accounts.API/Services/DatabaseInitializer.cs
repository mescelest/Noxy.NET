using Microsoft.Data.Sqlite;

namespace Noxy.NET.Accounts.API.Services;

// Before the first request: the database is migrated, and each app has its row and built-in roles.
public class DatabaseInitializer(IDbContextFactory<AccountsContext> factory, AppCatalog catalog, IOptions<ConfigConnectionString> configConnection) : IHostedService
{
    public const string UserRoleName = "User";
    public const string AdministratorRoleName = "Administrator";

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        string? directory = Path.GetDirectoryName(new SqliteConnectionStringBuilder(configConnection.Value.Database).DataSource);
        if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

        await using AccountsContext context = await factory.CreateDbContextAsync(cancellationToken);
        await context.Database.MigrateAsync(cancellationToken);

        HashSet<string> existing = [.. await context.App.Select(x => x.Key).ToListAsync(cancellationToken)];
        foreach (ConfigApp app in catalog.All.Where(x => !existing.Contains(x.Key)))
        {
            TableRole user = new() { AppKey = app.Key, Name = UserRoleName, Rights = AppRightEnum.None, Kind = RoleKindEnum.User };
            context.App.Add(new() { Key = app.Key, DefaultRoleID = user.ID });
            context.Role.Add(user);
            context.Role.Add(new() { AppKey = app.Key, Name = AdministratorRoleName, Rights = AppRightEnum.All, Kind = RoleKindEnum.Administrator });
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}
