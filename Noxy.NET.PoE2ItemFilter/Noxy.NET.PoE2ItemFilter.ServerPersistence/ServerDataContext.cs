using Microsoft.EntityFrameworkCore;
using Noxy.NET.PoE2ItemFilter.ServerPersistence.Tables;

namespace Noxy.NET.PoE2ItemFilter.ServerPersistence;

public class ServerDataContext(DbContextOptions<ServerDataContext> options) : DbContext(options)
{
    public DbSet<TableLibraryItem> LibraryItem { get; set; } = null!;
    public DbSet<TableLibraryRevision> LibraryRevision { get; set; } = null!;
    public DbSet<TablePublication> Publication { get; set; } = null!;
    public DbSet<TablePublicationVersion> PublicationVersion { get; set; } = null!;
    public DbSet<TablePublisher> Publisher { get; set; } = null!;
}
