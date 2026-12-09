using Noxy.NET.Shared.UI.Enums;

namespace Noxy.NET.Shared.UI.Models;

public sealed class Toast
{
    public Guid ID { get; } = Guid.NewGuid();

    // Changed by the service when the toast is updated.
    public string Message { get; internal set; } = string.Empty;

    public StatusEnum Status { get; init; }

    // A permanent toast stays until it is dismissed; a temporary one expires on its own.
    public bool IsPermanent { get; init; }

    // How long a temporary toast stays once it is shown. Null follows the default of the service.
    public TimeSpan? Duration { get; init; }

    // A pinned toast is always shown, below the others and not counted against how many are shown at once, and has no way to be dismissed by the user. Only the code that raised it removes it, with Dismiss.
    public bool IsPinned { get; init; }

    // What the button of the toast does, when it has one. The toast stays: only the code that raised it removes it. Shown for a pinned toast, which has no dismiss button.
    public Action? CancelAction { get; init; }

    // What the cancel button is called for a screen reader and as its tooltip.
    public string? CancelLabel { get; init; }

    // How far along what the toast reports is, from 0 to 1. Null: the toast shows no bar. Changed by the service when the toast is updated.
    public double? Progress { get; internal set; }
}
