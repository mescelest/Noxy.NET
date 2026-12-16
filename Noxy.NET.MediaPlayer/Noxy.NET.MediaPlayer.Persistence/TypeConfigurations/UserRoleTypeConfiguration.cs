using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Noxy.NET.MediaPlayer.Persistence.Tables.Authentication;
using Noxy.NET.Shared.Server.Persistence;

namespace Noxy.NET.MediaPlayer.Persistence.TypeConfigurations;

// Roles are the media player's own, so the shared user table only holds the ID.
public class UserRoleTypeConfiguration : IEntityTypeConfiguration<TableUser>
{
    public void Configure(EntityTypeBuilder<TableUser> builder)
    {
        // A role that people hold cannot be deleted.
        builder.HasOne<TableRole>()
            .WithMany()
            .HasForeignKey(x => x.RoleID)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
