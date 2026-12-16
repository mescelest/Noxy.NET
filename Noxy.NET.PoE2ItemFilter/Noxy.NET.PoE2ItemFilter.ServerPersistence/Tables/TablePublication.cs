using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Noxy.NET.PoE2ItemFilter.Domain.Enums;

namespace Noxy.NET.PoE2ItemFilter.ServerPersistence.Tables;

[Table("Publication")]
[Index(nameof(OwnerID), nameof(Kind), nameof(RootID), IsUnique = true)]
public class TablePublication
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public Guid ID { get; init; }

    public Guid OwnerID { get; init; }
    public LibraryItemKindEnum Kind { get; init; }
    public Guid RootID { get; init; }

    [MaxLength(256)]
    public required string Name { get; set; }

    // Hidden from all but the owner. Its versions are kept.
    public bool IsWithdrawn { get; set; }

    public int LatestVersion { get; set; }
    public DateTime TimePublished { get; set; }
}
