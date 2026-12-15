using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Noxy.NET.PoE2ItemFilter.Domain.Enums;

namespace Noxy.NET.PoE2ItemFilter.ServerPersistence.Tables;

[Table("LibraryItem")]
[PrimaryKey(nameof(UserID), nameof(Kind), nameof(ItemID))]
[Index(nameof(UserID), nameof(Revision))]
public class TableLibraryItem
{
    public Guid UserID { get; init; }
    public LibraryItemKindEnum Kind { get; init; }
    public Guid ItemID { get; init; }

    public string? Json { get; set; }
    public long Revision { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime TimeModified { get; set; }
}
