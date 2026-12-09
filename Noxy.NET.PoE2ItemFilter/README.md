# Magpie

A Windows desktop editor for Path of Exile 2 loot filters. The code lives in `Noxy.NET.PoE2ItemFilter`; the app is called Magpie and ships as `Magpie.exe`.

Not affiliated with or endorsed by Grinding Gear Games.

## Projects

| Project                                | Holds                                                                             |
|----------------------------------------|-----------------------------------------------------------------------------------|
| `Noxy.NET.PoE2ItemFilter.Domain`       | The filter model and the compiler that writes the `.filter` text                  |
| `Noxy.NET.PoE2ItemFilter.Application`  | The interfaces the app needs (`IFilterStore`, `IFileDialogs`, `IBaseTypeCatalog`) |
| `Noxy.NET.PoE2ItemFilter.Persistence`  | The base types the picker offers (a database later)                               |
| `Noxy.NET.PoE2ItemFilter.Storage`      | Filters as JSON files, and the recovery copy of the open filter                   |
| `Noxy.NET.PoE2ItemFilter.Presentation` | State (Fluxor), effects, and the recovery watcher                                 |
| `Noxy.NET.PoE2ItemFilter.WindowsApp`   | The MAUI Blazor host, the screens and the Windows file dialogs                    |

The shared libraries are in `Shared/` at the repository root.

## Recovery

While a filter is open, a copy is written to `recovery/recovery.json` in the app data folder after a second without changes. It is removed after a successful JSON export, or when you choose Restore or Discard at the next start.

## Publish

Needs the .NET 10 SDK (the MAUI Windows build does not work with SDK 11 previews). From a folder whose `global.json` selects SDK 10:

```
dotnet publish Noxy.NET.PoE2ItemFilter/Noxy.NET.PoE2ItemFilter.WindowsApp/Noxy.NET.PoE2ItemFilter.WindowsApp.csproj -c Release -f net10.0-windows10.0.19041.0 -r win-x64 --self-contained -o <output folder>
```

The folder then holds `Magpie.exe`.
