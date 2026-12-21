using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Noxy.NET.PoE2ItemFilter.ServerPersistence.Tables;

// The JSON has no length limit on purpose: its size is limited by the server's configuration, and SQLite stores every text as TEXT and would not enforce a column limit.
// ReSharper disable EntityFramework.ModelValidation.UnlimitedStringLength
[Table("PublicationVersion")]
[PrimaryKey(nameof(PublicationID), nameof(Number))]
public class TablePublicationVersion
{
    public Guid PublicationID { get; init; }
    public int Number { get; init; }
    public Guid AuthorID { get; init; }
    [Column(TypeName = "TEXT")]
    public required string Json { get; init; }
    public DateTime TimePublished { get; init; }
}
