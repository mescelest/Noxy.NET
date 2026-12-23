using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Noxy.NET.IdleGame.Domain;

namespace Noxy.NET.IdleGame.ServerPersistence.TypeConfigurations;

public class GameBuildingTypeConfiguration : IEntityTypeConfiguration<GameBuilding>
{
    public void Configure(EntityTypeBuilder<GameBuilding> builder)
    {
        builder.ToTable("GameBuilding");
        builder.HasKey(x => x.ID);
        builder.Property(x => x.ID).ValueGeneratedNever();
    }
}
