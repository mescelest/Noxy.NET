using System.ComponentModel.DataAnnotations.Schema;

namespace Noxy.NET.PoE2ItemFilter.Persistence.Tables;

// The texts have no length limit on purpose: SQLite stores every one as TEXT and would not enforce a limit.
// ReSharper disable EntityFramework.ModelValidation.UnlimitedStringLength
public class TableCategoryTerm
{
    [Column(TypeName = "TEXT")]
    public string CategoryName { get; set; } = string.Empty;

    public Guid TermID { get; set; }

    public int Position { get; set; }
}
