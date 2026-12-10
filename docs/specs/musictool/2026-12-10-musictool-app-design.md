# MusicTool

## Intent

The user downloads songs with `program.exe` (yt-dlp), which gives an MP3 and a JSON file of information about it. They want a small window for this: enter a URL and a place to save, press a button, watch the output, and get an MP3 with the information from the
JSON written into it.

## Goals

- A URL field, a save folder field with a folder picker, and a Run button.
- The output of `program.exe` is shown in a box as it arrives.
- The tools are included with the build, so there is nothing to set up.
- A checkbox downloads a playlist, optionally only the songs at chosen indexes.
- The MP3 in the save folder has its metadata written from the JSON.

## Non-goals

- Several URLs at once.
- Picking playlist songs from a list of their names.
- Formats other than MP3.
- Editing the metadata by hand.
- A download history.
- Downloading the tools from inside the app.

## Anti-goals

- A run that reports success but leaves an MP3 without metadata.
- A half-finished or untagged file in the save folder.
- An existing file being overwritten.

## Constraints

- The code is `Noxy.NET.MusicTool`; the app is called MusicTool and ships as `MusicTool.exe` (the user's choice).
- Windows only.
- MAUI Blazor on .NET 10, unpackaged, like Magpie (the user's choice).
- The tools are `program.exe`, `deno.exe`, `ffmpeg.exe` and `ffprobe.exe`, all x64. They were copied from `D:\C# Projects\Downloader` into the app's `Tools/` folder on 2026-12-10.
- The tools are not committed to git: they are large (`ffmpeg.exe` alone is 173 MB, over GitHub's 100 MB file limit).

## Approaches

- **A. A Windows app like Magpie (chosen).** Looks like the other apps and reuses the shared controls. The most project setup.
- **B. A single WPF project.** Less setup, but none of the shared controls.
- **C. A PowerShell script with a window.** No build, but live output is awkward and it is hard to extend.

## Design

The items below are proposals unless the Goals already say them.

### Screen

One page, no navigation.

```
┌─ MusicTool ───────────────────────────────┐
│ URL      [ https://...                  ] │
│ Save to  [ D:\Music              ] [...]  │
│ [x] Playlist   Songs [ 1, 3, 5-8        ] │
│                [ Update tools ]   [ Run ] │
│ ┌───────────────────────────────────────┐ │
│ │ [download]  42% of 4.8MiB             │ │
│ │ [ExtractAudio] Destination: ...       │ │
│ └───────────────────────────────────────┘ │
└───────────────────────────────────────────┘
```

- Run is disabled while the URL or the save folder is empty. While running it becomes Cancel.
- The output box has a fixed height, scrolls, follows the newest line, and is cleared at the start of a run. Error lines are shown in the error colour.
- The save folder is remembered between starts. The URL is not.
- The Songs field is enabled only when Playlist is ticked. It takes indexes and ranges starting at 1 (`1, 3, 5-8`). Empty means all. Anything else disables Run.
- Update tools runs `program.exe -U` and shows its output in the box. Sites change often, so an old `program.exe` stops working.

### Tools in the build

- They are put in `Noxy.NET.MusicTool.WindowsApp/Tools/` (the `.exe` files are git-ignored; `Noxy.NET.MusicTool/README.md` says which are needed) and copied to `Tools/` beside the app on build and publish.
- The build fails with a message naming any tool that is missing there.
- The app adds that folder to the front of the child process's `PATH`.

### A run

1. Make a new temporary folder.
2. Start `program.exe` with these arguments, passed as a list so that nothing in the URL is read as an option:
   `--ignore-config --newline --encoding utf-8 -x --audio-format mp3 --write-info-json --write-thumbnail --convert-thumbnails jpg --no-write-playlist-metafiles --js-runtimes deno:<tools>\deno.exe -o <temp>\%(id)s.%(ext)s --no-simulate --print-to-file after_move:%(id)s <temp>\finished.txt`
   then `--no-playlist`, or for a playlist `--yes-playlist --ignore-errors` and `--playlist-items <songs>` (spaces removed) when Songs is filled in,
   then `-- <url>`.
3. Show standard output and standard error line by line.
4. For each song listed in `finished.txt` (only completely finished songs are), write the metadata and move it to the save folder.
5. Say how many songs were saved, and which failed.
6. Delete the temporary folder, whether the run worked or not.

In a playlist, a song that fails does not stop the others. A single download with a non-zero exit saves nothing.

Cancel stops `program.exe` and the processes it started, and saves nothing.

### Metadata

Written with TagLibSharp, as the media player does. A value that is not in the JSON is left unset.

| Tag    | From the JSON, first one present                     |
|--------|------------------------------------------------------|
| Title  | `track`, `title`                                     |
| Artist | `artists`, `artist`, `uploader` (without " - Topic") |
| Album  | `album`                                              |
| Year   | `release_year`, the year of `upload_date`            |
| Track  | `track_number`                                       |
| Genre  | `genres`, `genre`                                    |
| Cover  | the downloaded `.jpg`                                |

### File name

`Artist - Title.mp3`, or `Title.mp3` without an artist. Characters Windows does not allow are replaced with `_`. If the name is taken, ` (2)`, ` (3)` and so on is added.

### Where it lives

- `Noxy.NET.MusicTool/Noxy.NET.MusicTool`: a plain library with the run, the JSON reading, the tag writing, the song index check, the file naming and the settings.
- `Noxy.NET.MusicTool/Noxy.NET.MusicTool.WindowsApp`: the MAUI Blazor host and the screen. It uses `Noxy.NET.Shared.UI` controls and `Noxy.NET.Shared.Windows` for the folder picker and window placement.
- Both are added to `Noxy.NET.sln`.
- Two projects instead of Magpie's six: there is one screen and no database.

### Testing

Unit tests in `Noxy.NET.Test.UnitTest` for the argument list, the song index check, the JSON to metadata mapping and the file naming. The run against the real `program.exe` is checked by hand.

## Left to the builder

- Texts, icons and window size.
- How the page state is held.

## Built

2026-12-10, as designed. Checked: unit tests, an app build, a launch, and one real single-song download through the library (title, artist, album, year and cover written). Not yet tried by hand in the window: a playlist, Cancel, Update tools.
