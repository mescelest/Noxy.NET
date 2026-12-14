using Fluxor;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Features.Files;

// How many file operations are running. A count, not a flag: a second one may start while a dialog of the first is open.
[FeatureState]
public record FilterFileState
{
    public int RunningCount { get; init; }

    public bool IsBusy => RunningCount > 0;
}
