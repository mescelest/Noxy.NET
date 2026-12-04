using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Noxy.NET.MediaPlayer.Persistence.Tables.Authentication;

namespace Noxy.NET.MediaPlayer.Persistence.TypeConfigurations;

public class ServerSettingTypeConfiguration : IEntityTypeConfiguration<TableServerSetting>
{
    public void Configure(EntityTypeBuilder<TableServerSetting> builder)
    {
        builder.Property(e => e.ID).ValueGeneratedNever();

        // A role that is the default cannot be deleted; the handler says so before the database has to.
        builder.HasOne(e => e.DefaultRole)
            .WithMany()
            .HasForeignKey(x => x.DefaultRoleID)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
