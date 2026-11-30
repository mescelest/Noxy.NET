using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Noxy.NET.MediaPlayer.Persistence.Tables.Lyrics;

namespace Noxy.NET.MediaPlayer.Persistence.TypeConfigurations;

public class LyricsTypeConfiguration : IEntityTypeConfiguration<TableLyrics>
{
    public void Configure(EntityTypeBuilder<TableLyrics> builder)
    {
        builder.Property(e => e.ID).ValueGeneratedNever();

        builder.HasOne(e => e.User)
            .WithMany()
            .HasForeignKey(x => x.UserID)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
