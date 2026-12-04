using Fluxor;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.MediaPlayer.Presentation.Features.Search;

// Kept for the session only: nothing here is stored, so a restart clears the tabs.
[FeatureState]
public record FeatureSearchState
{
    // Whether the search box is on screen.
    public bool IsBoxOpen { get; init; }

    // The searches the user sent to the Search page, in the order of the tab strip. There is always at least one: a blank tab to type in.
    public List<SearchTab> TabList { get; init; }

    // The tab that is shown.
    public Guid? SelectedTabID { get; init; }

    public FeatureSearchState()
    {
        SearchTab blank = SearchTab.Blank();
        TabList = [blank];
        SelectedTabID = blank.ID;
    }
}
