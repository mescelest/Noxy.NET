using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Noxy.NET.MediaPlayer.Domain.Declarations;
using Noxy.NET.MediaPlayer.Persistence.Abstractions.Tables;
using Noxy.NET.MediaPlayer.Persistence.Tables.Authentication;

namespace Noxy.NET.MediaPlayer.Persistence.Tables.Lyrics;

[Table("Lyrics")]
[Index(nameof(UserID), nameof(MatchKey), IsUnique = true)]
public class TableLyrics : BaseTable
{
    [Required]
    public Guid UserID { get; set; }

    [ForeignKey(nameof(UserID))]
    public TableUser? User { get; set; }

    [Required]
    [MaxLength(255)]
    public required string Title { get; set; }

    [MaxLength(255)]
    public string? Artist { get; set; }

    [MaxLength(255)]
    public string? Album { get; set; }

    [Required]
    [MaxLength(800)]
    public required string MatchKey { get; set; }

    [Required]
    [MaxLength(LyricsLimit.MaxTextLength)]
    public required string Text { get; set; }

    [Required]
    public bool IsTimed { get; set; }

    [Required]
    public DateTime TimeModified { get; set; }
}
