using Fluxor;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.MediaPlayer.Presentation.Features.TableColumns;

// The columns and widths of each song table on this device. A table that is not in the map has the default layout.
[FeatureState]
public record FeatureTableLayoutState
{
    public IReadOnlyDictionary<TableKindEnum, TableLayout> LayoutMap { get; init; } = new Dictionary<TableKindEnum, TableLayout>();
}
