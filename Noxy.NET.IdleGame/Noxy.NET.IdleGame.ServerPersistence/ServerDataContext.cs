using Microsoft.EntityFrameworkCore;
using Noxy.NET.IdleGame.Domain;

namespace Noxy.NET.IdleGame.ServerPersistence;

public class ServerDataContext(DbContextOptions<ServerDataContext> options) : DbContext(options)
{
    public DbSet<Game> Game { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ApplyConfigurationsFromAssembly(typeof(ServerDataContext).Assembly);
    }
}
