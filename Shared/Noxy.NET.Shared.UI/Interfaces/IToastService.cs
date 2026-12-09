using Noxy.NET.Shared.UI.Enums;
using Noxy.NET.Shared.UI.Models;

namespace Noxy.NET.Shared.UI.Interfaces;

public interface IToastService
{
    // Raised whenever a toast is shown, dismissed or expires.
    event Action? Changed;

    // How many toasts are shown at once: the rest wait, in the order they were raised, until there is room. At least 1.
    int MaxVisible { get; set; }

    // How long a temporary toast stays when it has no duration of its own. More than zero.
    TimeSpan DefaultDuration { get; set; }

    List<Toast> GetVisibleList();

    List<Toast> GetWaitingList();

    // The temporary toast's time only starts when it is shown, not while it waits. Raising the same message with the same status while it is still shown or waiting returns that toast instead of adding another.
    Toast Show(string message, StatusEnum status, bool isPermanent, TimeSpan? duration = null);

    // An error stays until it is dismissed, unless said otherwise.
    Toast ShowError(string message, bool isPermanent = true, TimeSpan? duration = null);

    Toast ShowWarning(string message, bool isPermanent = false, TimeSpan? duration = null);

    Toast ShowInfo(string message, bool isPermanent = false, TimeSpan? duration = null);

    Toast ShowSuccess(string message, bool isPermanent = false, TimeSpan? duration = null);

    // A pinned toast with a progress bar, from 0 to 1 (clamped): always shown, below the others, with no way for the user to dismiss it. It stays until the caller dismisses it, and is changed with Update. With onCancel the toast has a cancel button that runs it (the toast stays until the caller dismisses it); cancelLabel names that button. Never merged with another toast: each call is its own.
    Toast ShowProgress(string message, double progress, StatusEnum status = StatusEnum.Info, Action? onCancel = null, string? cancelLabel = null);

    // Changes the message and the progress of a toast that is shown or still waiting, and raises Changed when either differs. The progress is clamped to 0 to 1. An unknown or dismissed id is ignored.
    void Update(Guid id, string message, double? progress);

    // Removes a toast that is shown or still waiting. An unknown id is ignored.
    void Dismiss(Guid id);

    void Clear();
}
