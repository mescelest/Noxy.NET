using Microsoft.EntityFrameworkCore;
using Noxy.NET.IdleGame.Domain;

namespace Noxy.NET.IdleGame.ServerPersistence;

public class ServerDataContext(DbContextOptions<ServerDataContext> options) : DbContext(options)
{
    public DbSet<TableUser> User { get; set; } = null!;
    public DbSet<TableExternalLogin> ExternalLogin { get; set; } = null!;
    public DbSet<TableRefreshToken> RefreshToken { get; set; } = null!;
    public DbSet<TableInvite> Invite { get; set; } = null!;
    public DbSet<Game> Game { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ApplyAccountConfigurations();
        builder.ApplyConfigurationsFromAssembly(typeof(ServerDataContext).Assembly);
    }
}
