namespace Noxy.NET.PoE2ItemFilter.Domain.Models;

// The text of the filter, and what of the user's filter is not in it because the game no longer has it.
public sealed record FilterCompileResult(string Text, int ItemsLeftOut, int BlocksSkipped);
