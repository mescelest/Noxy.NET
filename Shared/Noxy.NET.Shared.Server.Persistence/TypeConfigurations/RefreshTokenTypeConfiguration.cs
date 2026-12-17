using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Noxy.NET.Shared.Server.TypeConfigurations;

public class RefreshTokenTypeConfiguration : IEntityTypeConfiguration<TableRefreshToken>
{
    public void Configure(EntityTypeBuilder<TableRefreshToken> builder)
    {
        builder.Property(e => e.ID).ValueGeneratedNever();

        builder.HasOne(e => e.User)
            .WithMany()
            .HasForeignKey(x => x.UserID)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
