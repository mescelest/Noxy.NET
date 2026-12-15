using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Noxy.NET.PoE2ItemFilter.ServerPersistence.Tables;

[Table("LibraryRevision")]
public class TableLibraryRevision
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public Guid UserID { get; init; }

    public long Revision { get; set; }
}
