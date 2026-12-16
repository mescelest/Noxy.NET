using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Noxy.NET.PoE2ItemFilter.ServerPersistence.Tables;

// The name others see an account's publications under.
[Table("Publisher")]
[Index(nameof(NameNormalized), IsUnique = true)]
public class TablePublisher
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public Guid UserID { get; init; }

    [MaxLength(50)]
    public required string Name { get; set; }

    [MaxLength(50)]
    public required string NameNormalized { get; set; }
}
