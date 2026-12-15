using Microsoft.EntityFrameworkCore;
using Noxy.NET.PoE2ItemFilter.Persistence.Tables;

namespace Noxy.NET.PoE2ItemFilter.Persistence;

public class GameDataContext(DbContextOptions<GameDataContext> options) : DbContext(options)
{
    public DbSet<TableTerm> Terms => Set<TableTerm>();

    public DbSet<TableCategory> Categories => Set<TableCategory>();

    public DbSet<TableCategoryTerm> CategoryTerms => Set<TableCategoryTerm>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TableTerm>(entity =>
        {
            entity.HasKey(x => x.ID);
            entity.Property(x => x.Kind).HasConversion<string>();
            // Most of what the game has can be dropped, so a row that says nothing is droppable.
            entity.Property(x => x.IsDroppable).HasDefaultValue(true);
            // The patches find their base types by name.
            entity.HasIndex(x => x.Name);
        });

        modelBuilder.Entity<TableCategory>().HasKey(x => x.Name);

        modelBuilder.Entity<TableCategoryTerm>().HasKey(x => new { x.CategoryName, x.TermID });
    }
}
