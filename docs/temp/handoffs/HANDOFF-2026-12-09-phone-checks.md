# Handoff 2026-12-09: server update and phone checks

Builds on `HANDOFF-2026-12-08-server-update.md`; its "Do first" steps still apply and nothing in them is confirmed done.

## State

- Branch `main`, HEAD `d9d411ec`. **Nothing is committed**: about 160 modified files, new ones staged with `git add`.
- Work in the tree: playlist picture and mark (server, Windows, phone), and the phone fixes plan (`docs/temp/plans/2026-12-08-phone-fixes.md`: playlist duration and Home squares, device rename over the hub, notification position and seek, pause on unplugging, search key, loaders, admin rows with menus, admin tabs and title, `NewRoleButton`, setting help sheet, lyrics spacing, long press on player art).
- Both specs have a "Built" section: `docs/specs/mediaplayer/2026-12-08-phone-fixes-design.md`, `2026-12-08-playlist-picture-and-mark-design.md`.
- The plan's checkboxes are all still `[ ]` and the SDD ledger stops at Task 4, but the Built sections describe every task as made. Last full test run on record: 4534 passing (Task 3). Run the tests and the App build again before trusting either.

## Do first

1. Server: steps 1 to 4 of the 2026-12-08 handoff (SSH, add `TimeArtModified` by hand, `deploy.ps1`, rebuild Windows app).
2. Run all tests (`dotnet run -- -class`, see the memory note) and the phone App build into a scratch folder.

## Check on the devices

- Pictures: choose a playlist picture on each app; see it on the other.
- Phone: Home squares and their play button; playlist menu (long press, Edit sheet height); state icons; keyboard search key; loaders centered; invite form on one line; admin tabs, title, new role button; long press on admin rows and on the player art; setting help sheet; lyrics spacing; sign out asks twice; unplugging pauses; notification time and drag to seek; a rename seen on Windows.
- **Not reproduced yet:** changing an ordinary user's role on the phone (Task 7). If the select fails, use systematic-debugging.
- Windows: sidebar state icons while playing and downloading.

## Known gaps

- A playlist cached on a device shows 0:00 duration until it is next read (played or changed). Deliberate: no backfill before production.
- A deleted playlist's cached picture stays on a device until local data is wiped.
- Song metadata editing and the song edit page on the phone are not designed.

## Clean up once the checks pass

- Delete unused `InviteRow.razor.css`, `AdminRoleCard.razor.css`, `AdminUserCard.razor.css` (phone).
- Delete the finished plan `docs/temp/plans/2026-12-08-phone-fixes.md` and `docs/temp/sdd/2026-12-08-phone-fixes/` (name them to the user first; no `rm` in repo commands).
- Delete old handoffs that are done.
- Commit only when the user asks.
