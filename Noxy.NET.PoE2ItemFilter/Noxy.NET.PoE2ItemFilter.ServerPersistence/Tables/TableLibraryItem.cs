using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Noxy.NET.PoE2ItemFilter.Domain.Enums;

namespace Noxy.NET.PoE2ItemFilter.ServerPersistence.Tables;

// The JSON has no length limit on purpose: its size is limited by the server's configuration, and SQLite stores every text as TEXT and would not enforce a column limit.
// ReSharper disable EntityFramework.ModelValidation.UnlimitedStringLength
[Table("LibraryItem")]
[PrimaryKey(nameof(UserID), nameof(Kind), nameof(ItemID))]
[Index(nameof(UserID), nameof(Revision))]
public class TableLibraryItem
{
    public Guid UserID { get; init; }
    public LibraryItemKindEnum Kind { get; init; }
    public Guid ItemID { get; init; }

    [Column(TypeName = "TEXT")]
    public string? Json { get; set; }
    public long Revision { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime TimeModified { get; set; }
}
