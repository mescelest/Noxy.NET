# MusicTool

A small Windows app that downloads a song, or a playlist, as MP3 and writes its metadata into the file. The code lives in `Noxy.NET.MusicTool`; the app is called MusicTool and ships as `MusicTool.exe`.

## Tools you need

The app runs these programs, which are not in git. Put the x64 versions in `Noxy.NET.MusicTool.WindowsApp/Tools/` before building.

| File          | What it is                               | Where to get it                           |
|---------------|------------------------------------------|-------------------------------------------|
| `program.exe` | yt-dlp (`yt-dlp.exe`, renamed)           | https://github.com/yt-dlp/yt-dlp/releases |
| `deno.exe`    | Deno (`deno-x86_64-pc-windows-msvc.zip`) | https://github.com/denoland/deno/releases |
| `ffmpeg.exe`  | FFmpeg                                   | https://www.gyan.dev/ffmpeg/builds/       |
| `ffprobe.exe` | Comes with FFmpeg                        | https://www.gyan.dev/ffmpeg/builds/       |

## Publish

Needs the .NET 10 SDK (the MAUI Windows build does not work with SDK 11 previews). From a folder whose `global.json` selects SDK 10:

```
dotnet publish Noxy.NET.MusicTool/Noxy.NET.MusicTool.WindowsApp/Noxy.NET.MusicTool.WindowsApp.csproj -c Release -f net10.0-windows10.0.19041.0 -r win-x64 --self-contained -o <output folder>
```

The folder then holds `MusicTool.exe`, with the tools in `Tools/`.
