using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Noxy.NET.Shared.Server.TypeConfigurations;

public class InviteTypeConfiguration : IEntityTypeConfiguration<TableInvite>
{
    public void Configure(EntityTypeBuilder<TableInvite> builder)
    {
        builder.Property(e => e.ID).ValueGeneratedNever();

        builder.HasOne(e => e.CreatedByUser)
            .WithMany()
            .HasForeignKey(x => x.CreatedByUserID)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
