using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Noxy.NET.PoE2ItemFilter.ServerPersistence.Tables;

[Table("PublicationVersion")]
[PrimaryKey(nameof(PublicationID), nameof(Number))]
public class TablePublicationVersion
{
    public Guid PublicationID { get; init; }
    public int Number { get; init; }
    public Guid AuthorID { get; init; }
    public required string Json { get; init; }
    public DateTime TimePublished { get; init; }
}
