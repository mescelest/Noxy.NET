using System.ComponentModel;

namespace Noxy.NET.Shared.UI.Enums;

// What a field has found out about its value, shown as an icon after it.
public enum InputStateEnum
{
    None,
    Unknown,
    Working,
    Success,
    Error
}

public static class InputStateEnumExtensions
{
    public static string ToText(this InputStateEnum value)
    {
        return value switch
        {
            InputStateEnum.None => "none",
            InputStateEnum.Unknown => "unknown",
            InputStateEnum.Working => "working",
            InputStateEnum.Success => "success",
            InputStateEnum.Error => "error",
            _ => throw new InvalidEnumArgumentException(nameof(value), (int)value, typeof(InputStateEnum))
        };
    }
}
