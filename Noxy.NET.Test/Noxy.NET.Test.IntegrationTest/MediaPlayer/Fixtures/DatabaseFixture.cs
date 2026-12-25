using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Noxy.NET.MediaPlayer.Application.Interfaces;
using Noxy.NET.MediaPlayer.Persistence;
using Noxy.NET.MediaPlayer.Persistence.Mappers;
using TableUser = Noxy.NET.MediaPlayer.Persistence.Tables.TableUser;
using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.MediaPlayer.Fixtures;

public sealed class DatabaseFixture : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly DbContextOptions<DataContext> _options;

    public DatabaseFixture()
    {
        _connection.Open();

        _options = new DbContextOptionsBuilder<DataContext>().UseSqlite(_connection).Options;
        using (DataContext context = new(_options))
        {
            context.Database.EnsureCreated();
        }

        Time = new();
        UoWFactory = new UnitOfWorkFactory(new ContextFactory(_options), new EntityToTableMapper(), new TableToEntityMapper());
    }

    public FakeTimeProvider Time { get; }
    public IUnitOfWorkFactory UoWFactory { get; }

    // A person with a row here, as the server makes one for whoever it lets in.
    public async Task<TableUser> AddUser(string email = "user@example.com")
    {
        TableUser user = new() { ID = Guid.CreateVersion7(), Email = email, TimeCreated = Time.GetUtcNow().UtcDateTime };
        await using DataContext context = CreateContext();
        context.User.Add(user);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        return user;
    }

    // A separate context, for looking at the tables directly.
    public DataContext CreateContext()
    {
        return new(_options);
    }

    public void Dispose()
    {
        _connection.Dispose();
    }

    private sealed class ContextFactory(DbContextOptions<DataContext> options) : IDbContextFactory<DataContext>
    {
        public DataContext CreateDbContext()
        {
            return new(options);
        }
    }
}
