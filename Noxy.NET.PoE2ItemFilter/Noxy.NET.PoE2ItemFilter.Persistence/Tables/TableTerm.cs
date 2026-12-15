using System.ComponentModel.DataAnnotations.Schema;
using Noxy.NET.PoE2ItemFilter.Domain.Enums;

namespace Noxy.NET.PoE2ItemFilter.Persistence.Tables;

// The texts have no length limit on purpose: SQLite stores every one as TEXT and would not enforce a limit.
// ReSharper disable EntityFramework.ModelValidation.UnlimitedStringLength
public class TableTerm
{
    public Guid ID { get; set; }

    [Column(TypeName = "TEXT")]
    public GameTermKindEnum Kind { get; set; }

    [Column(TypeName = "TEXT")]
    public string Name { get; set; } = string.Empty;

    [Column(TypeName = "TEXT")]
    public string? RemovedInPatch { get; set; }

    public Guid? ReplacedByID { get; set; }

    public bool IsDroppable { get; set; } = true;
}
