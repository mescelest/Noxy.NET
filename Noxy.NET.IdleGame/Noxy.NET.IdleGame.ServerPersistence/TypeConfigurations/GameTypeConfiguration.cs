using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Noxy.NET.IdleGame.Domain;

namespace Noxy.NET.IdleGame.ServerPersistence.TypeConfigurations;

public class GameTypeConfiguration : IEntityTypeConfiguration<Game>
{
    public void Configure(EntityTypeBuilder<Game> builder)
    {
        builder.ToTable("Game");
        builder.HasKey(x => x.ID);
        builder.Property(x => x.ID).ValueGeneratedNever();
        builder.HasIndex(x => x.UserID).IsUnique();
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.HasMany(x => x.BuildingList).WithOne().HasForeignKey(x => x.GameID);
        builder.HasMany(x => x.WorkerList).WithOne().HasForeignKey(x => x.GameID);
    }
}
