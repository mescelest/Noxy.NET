using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Noxy.NET.MediaPlayer.Persistence.Tables.Authentication;

namespace Noxy.NET.MediaPlayer.Persistence.TypeConfigurations;

public class RoleTypeConfiguration : IEntityTypeConfiguration<TableRole>
{
    public void Configure(EntityTypeBuilder<TableRole> builder)
    {
        builder.Property(e => e.ID).ValueGeneratedNever();
    }
}
