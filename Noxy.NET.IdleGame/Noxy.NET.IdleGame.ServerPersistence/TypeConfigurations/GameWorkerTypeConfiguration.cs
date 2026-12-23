using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Noxy.NET.IdleGame.Domain;

namespace Noxy.NET.IdleGame.ServerPersistence.TypeConfigurations;

public class GameWorkerTypeConfiguration : IEntityTypeConfiguration<GameWorker>
{
    public void Configure(EntityTypeBuilder<GameWorker> builder)
    {
        builder.ToTable("GameWorker");
        builder.HasKey(x => x.ID);
        builder.Property(x => x.ID).ValueGeneratedNever();
    }
}
