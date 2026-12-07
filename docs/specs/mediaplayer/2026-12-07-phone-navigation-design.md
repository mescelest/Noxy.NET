# Phone navigation: header, sidebar, bottom bar

## Intent

The user wants every part of the phone app reachable from one menu, like the Windows app's sidebar, with quick access to the most used pages in the bottom bar.

## Goals and non-goals

- Goals: an app header with a menu button, a sidebar with the links below, the new bottom bar, and blank pages for what does not exist yet.
- Non-goals: building Search, the lyrics editor or the organiser; restyling page contents.
- Anti-goals: playlists or sub-pages listed in the sidebar; a sidebar that opens by swiping from the edge (that is Android's back gesture).

## Approaches

- **Header plus sidebar and bottom bar (chosen by the user).** Everything in one place; costs a header's height.
- More bottom bar items or links on Settings: no room, and the rest stays hidden.

## Design

Sidebar, in named blocks (the user's choice after seeing it with gaps only):

    Home

    MUSIC: Library, Playlists, Search, Queue
    TOOLS: Lyrics, Organiser
    ACCOUNT: Invites, Administration, Settings

Sign out is not in the sidebar: it is at the top of the Settings page, with an icon and a second tap to confirm (the user: rarely wanted, and not something to press by accident).

Bottom bar: Home, Library, Search, Queue.

Search, Lyrics editor and Organiser are blank pages (header only) for now. This replaces the earlier decision to leave the lyrics editor and organiser off the phone.

Proposed by Claude and approved by the user:

- The header holds the menu button and the page name, which replaces the large page headings. On a page drilled into (an album, artist, genre, playlist or song) a back arrow takes the menu button's place. The offline notice sits in the header.
- The current page is highlighted in the sidebar. The sidebar closes after a link, on a tap outside it and on Android's back.
- Invites and Administration show only with the rights, as now. Their links leave the Settings page.
- Every page has the header and sidebar, the lyrics view too (the user, after trying it without).
- The full player is not a page: it slides up from the mini player over whatever is showing (the user: the mini player should seem to turn into it), covering the mini player and leaving the bottom bar. Back, the arrow or a bottom bar link slides it down.

## Left to the builder

Component breakdown, icons, sidebar width and animation.
