# Handoff 2026-12-08: update the server

## Do first (2026-12-09)

1. Check SSH works: `ssh <user>@192.168.1.210`. On 2026-12-08 it closed the connection before its greeting. If it still does, restart the server; then `sudo journalctl -u ssh -n 50`.
2. **Add the database column by hand** (the deploy script will not: `Initial` is already recorded as applied). Service name `mediaplayer` unless you chose another:

   ```bash
   sudo systemctl stop mediaplayer
   cp /var/lib/mediaplayer/Noxy.NET.MediaPlayer.sqlite /var/lib/mediaplayer/Noxy.NET.MediaPlayer.sqlite.bak-before-picture
   sqlite3 /var/lib/mediaplayer/Noxy.NET.MediaPlayer.sqlite 'ALTER TABLE "Playlist" ADD "TimeArtModified" TEXT NULL;'
   ```

   Skip it if the database starts fresh.
3. Run `Noxy.NET.MediaPlayer/deploy/deploy.ps1` to publish. It starts the service again.
4. Rebuild and restart the Windows app. The phone already has the newest build.

## Then check

- Choose a playlist picture on each app; see it on the other.
- Phone: playlist menu (long press, Edit sheet height), state icons.
- Windows: sidebar state icons while playing and downloading.

## Still open

- Nothing is committed.
- Unused files that can be deleted: `InviteRow.razor.css`, `AdminRoleCard.razor.css`, `AdminUserCard.razor.css` (phone), and the finished plan `docs/temp/plans/2026-12-08-phone-fixes.md` with `docs/temp/sdd/2026-12-08-phone-fixes/`.
- Editing song metadata and the song edit page on the phone are not designed yet.
- Design: `docs/specs/mediaplayer/2026-12-08-playlist-picture-and-mark-design.md`.
