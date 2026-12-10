using System.ComponentModel.DataAnnotations.Schema;

namespace Noxy.NET.PoE2ItemFilter.Persistence.Tables;

// The texts have no length limit on purpose: SQLite stores every one as TEXT and would not enforce a limit.
// ReSharper disable EntityFramework.ModelValidation.UnlimitedStringLength
public class TableCategory
{
    [Column(TypeName = "TEXT")]
    public string Name { get; set; } = string.Empty;

    public int Position { get; set; }
}
