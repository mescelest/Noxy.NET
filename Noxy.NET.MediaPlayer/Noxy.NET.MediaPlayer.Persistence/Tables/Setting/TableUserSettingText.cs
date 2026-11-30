using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Noxy.NET.MediaPlayer.Persistence.Tables.Setting;

[Table("UserSettingText")]
public class TableUserSettingText : TableUserSetting
{
    [Required]
    [MaxLength(500)]
    public required string Value { get; set; }
}
