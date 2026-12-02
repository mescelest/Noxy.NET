using Fluxor;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.MediaPlayer.Presentation.Features.Search;

// Kept for the session only: nothing here is stored, so a restart clears the tabs.
[FeatureState]
public record FeatureSearchState
{
    // Whether the search box is on screen.
    public bool IsBoxOpen { get; init; }

    // The searches the user sent to the Search page, in the order of the tab strip.
    public List<SearchTab> TabList { get; init; } = [];

    // The tab that is shown, or null when there is none.
    public Guid? SelectedTabID { get; init; }
}
