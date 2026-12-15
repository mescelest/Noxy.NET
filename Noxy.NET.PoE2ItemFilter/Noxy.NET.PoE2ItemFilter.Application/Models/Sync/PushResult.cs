namespace Noxy.NET.PoE2ItemFilter.Application.Models.Sync;

// Revision is the library's revision after the push, or the current one when the push was refused.
public record PushResult(bool IsAccepted, long Revision);
