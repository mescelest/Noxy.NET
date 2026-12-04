using Noxy.NET.MediaPlayer.Domain.Enums;

namespace Noxy.NET.MediaPlayer.Presentation.Models;

// One checkbox of the role dialog. A right the caller does not hold is shown but cannot be changed.
public record RightChoice(RightEnum Right, string Text, bool IsEnabled)
{
    public bool IsDisabled => !IsEnabled;
}
