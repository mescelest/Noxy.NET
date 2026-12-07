# Phone search

The phone's Search tab finds anything; the Library keeps its own box that filters songs. It uses the search the Windows app uses (`ISearchService`), without Windows' tabs. With the albums and artists lists gone, it is also the way to reach those.

## Built (2026-12-07)

- Songs, artists, albums and playlists, in that order, four of each. Songs are the Library's rows (same menu). Tapping an artist, album or playlist opens its page; its play button plays it.
- "Show all N" opens that group on its own (`search?group=Artist`), virtualized. "All results" and the back button return. Typing narrows the group that is open.
- The text stays when coming back from a result (`SearchMemory`).
- Before anything is typed there is only a hint. Recent searches were proposed and left open.
- The app ends above the keyboard (`KeyboardInsetsListener`), so the mini player and bottom bar stay in view.
