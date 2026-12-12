using System.ComponentModel.DataAnnotations.Schema;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Persistence.Abstractions.Tables;

namespace Noxy.NET.MediaPlayer.Persistence.Tables.Authentication;

/// <summary>The settings of the server as a whole: one row, with this ID.</summary>
[Table("ServerSetting")]
public class TableServerSetting : BaseTable
{
    public static readonly Guid SingleID = new("00000000-0000-0000-0000-000000000001");

    public RegistrationModeEnum RegistrationMode { get; set; }

    public Guid? DefaultRoleID { get; set; }

    public bool GenreSuggestionsEnabled { get; set; }

    [ForeignKey(nameof(DefaultRoleID))]
    public TableRole? DefaultRole { get; set; }
}
