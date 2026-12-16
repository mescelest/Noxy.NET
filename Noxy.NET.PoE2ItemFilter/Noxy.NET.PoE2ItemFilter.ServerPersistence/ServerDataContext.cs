using Microsoft.EntityFrameworkCore;
using Noxy.NET.PoE2ItemFilter.ServerPersistence.Tables;
using Noxy.NET.Shared.Server.Persistence;

namespace Noxy.NET.PoE2ItemFilter.ServerPersistence;

public class ServerDataContext(DbContextOptions<ServerDataContext> options) : DbContext(options)
{
    public DbSet<TableUser> User { get; set; } = null!;
    public DbSet<TableExternalLogin> ExternalLogin { get; set; } = null!;
    public DbSet<TableRefreshToken> RefreshToken { get; set; } = null!;
    public DbSet<TableInvite> Invite { get; set; } = null!;
    public DbSet<TableServerSetting> ServerSetting { get; set; } = null!;
    public DbSet<TableLibraryItem> LibraryItem { get; set; } = null!;
    public DbSet<TableLibraryRevision> LibraryRevision { get; set; } = null!;
    public DbSet<TablePublication> Publication { get; set; } = null!;
    public DbSet<TablePublicationVersion> PublicationVersion { get; set; } = null!;
    public DbSet<TablePublisher> Publisher { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ApplyAccountConfigurations();
    }
}
