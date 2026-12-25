using Microsoft.EntityFrameworkCore;
using Noxy.NET.Accounts.ServerPersistence.Tables;

namespace Noxy.NET.Accounts.ServerPersistence;

public class AccountsContext(DbContextOptions<AccountsContext> options) : DbContext(options)
{
    public DbSet<TableUser> User { get; set; } = null!;
    public DbSet<TableExternalLogin> ExternalLogin { get; set; } = null!;
    public DbSet<TableRefreshToken> RefreshToken { get; set; } = null!;
    public DbSet<TableApp> App { get; set; } = null!;
    public DbSet<TableRole> Role { get; set; } = null!;
    public DbSet<TableMembership> Membership { get; set; } = null!;
    public DbSet<TableRequest> Request { get; set; } = null!;
    public DbSet<TableInvite> Invite { get; set; } = null!;

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        DateTime now = DateTime.UtcNow;
        foreach (var entry in ChangeTracker.Entries<BaseTable>().Where(x => x.State == EntityState.Added && x.Entity.TimeCreated == default))
        {
            entry.Property(x => x.TimeCreated).CurrentValue = now;
        }

        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        builder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<TableRole>().Property(x => x.Name).UseCollation("NOCASE");
    }
}
