namespace Noxy.NET.PoE2ItemFilter.Domain.Models;

// The text of the filter, and what of the user's filter is not in it because the game no longer has it.
// ErrorList names what the library did not have (a deleted block or color): the rest is still compiled.
public sealed record FilterCompileResult(string Text, int ItemsLeftOut, int BlocksSkipped)
{
    public IReadOnlyList<string> ErrorList { get; init; } = [];
}
