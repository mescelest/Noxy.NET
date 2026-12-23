# Genre suggestions

Status: built, not yet tried in the running apps (2026-12-11).

## Intent

Giving songs genres is manual work. When an administrator turns it on, the song page suggests genres from a free online source, and the user picks the ones they want.

## Goals

- Suggest genres for one song, on the Windows and the phone song page.
- Off unless an administrator turns it on, which they can only do once the server config has a contact.
- Free to use, with no account or API key.

## Non-goals

- Suggestions for many songs at once (Organise), or at upload.
- Anything other than genres.
- Setting a genre's weight from the source's votes.

## Anti-goals

- Applying a genre the user did not pick.
- Sending anything to the source while the setting is off.

## Source

MusicBrainz web service (`https://musicbrainz.org/ws/2/`), JSON.

- At most one request per second for the whole server.
- It requires a User-Agent that names the application and a contact. Both come from configuration; no user's details are used. With no contact configured, there is no admin option and no button.
- Genres are part of its supplementary data, licensed CC BY-NC-SA: fine for personal use, to be looked at again before any commercial use.

Considered: Last.fm (better coverage, but needs a key and its tags are mostly not genres) and Discogs (needs a token, genres are per release).

## Design

### Turning it on

- With a contact in the server config, the admin panel of both apps shows a "Genre suggestions" switch, default off, with a help text saying that songs' titles, artists and albums are sent to MusicBrainz.
- It is a server setting, stored like the registration mode, and only an administrator can change it.
- It applies to everyone on the server. There is no per-user setting.
- Any signed-in user can ask whether it is available (contact configured) and enabled, which is how the apps decide what to show.

### Server

- An endpoint takes a media file ID and returns a list of genre names. It refuses a file that is not the user's, and any request while the feature is off or has no contact.
- Lookup:
    1. Search recordings by the song's title and first artist. A song with no artist gets no suggestions.
    2. Take the best match, if its score is 90 or higher.
    3. Use the recording's genres. If it has none, use those of its release group (preferring the one whose title matches the song's album), then those of the artist.
- Order by votes, drop those with no votes, return at most 8.
- Answers, including empty ones, are cached in memory for a day by artist, title and album.
- The client for MusicBrainz sits behind an interface, so tests never call the real service.

### Apps

- On the song page, next to the edit button of the genre row: a "Suggest genres" button, only when the feature is on. Nothing is looked up until it is pressed.
- The button opens a dialog (a bottom sheet on the phone) that loads the suggestions, showing a loading state meanwhile, and lists them with checkboxes, none ticked. "Add" puts the ticked ones in the edit; closing any other way changes nothing.
- The lookup uses the song as saved, not unsaved edits.
- Genres the song already has are left out of the list. Names are matched to the user's genres ignoring case.
- "Add" puts each ticked genre in the pending edit (`SongEdit`), creating those the user has none of by that name, in the same way as the genre picker does. Save and Discard work as for any other change.
- Shared logic lives in `Presentation`; each app only has its own components.

### When it goes wrong

- No match: the dialog says "No suggestions found".
- Source unreachable or rate limited: the dialog says "The genre service did not respond. Try again later." Nothing else on the page is affected.
- Offline: the button is disabled.

## Testing

- Unit: match threshold, the fallback order, sorting and the limit, the cache, the request spacing.
- Integration: the endpoint with a fake source, including the feature being off, no contact, another user's file, and a non-administrator trying to change the switch.
- Presentation: filtering out genres the song has, and adding the ticked ones to the edit.

## Built

As designed above. Notes:

- Config: `GenreSource:Contact` in the API settings. The switch is `ServerSetting.GenreSuggestionsEnabled` (migration `GenreSuggestions`).
- New genres are created with the name as MusicBrainz writes it (lower case).
- Tests never call MusicBrainz.
- 2026-12-22: the real service answered some requests with 500 or 503. A lookup is now two requests (the search, then one recording lookup that carries the genres of the recording, its release groups and its artist), and a 500 or 503 is asked again twice, after `GenreSource:RetryDelayMilliseconds` and then twice that.
- 2026-12-23: on Windows, "The genre service did not respond." now comes with a "Try again" button in place of "Add". "No suggestions found" has none, since the server caches that answer. The Android sheet is unchanged.
