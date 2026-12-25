# Magpie

A Windows desktop editor for Path of Exile 2 loot filters. The code lives in `Noxy.NET.PoE2ItemFilter`; the app is called Magpie and ships as `Magpie.exe`.

Not affiliated with or endorsed by Grinding Gear Games.

## Projects

| Project                                | Holds                                                                             |
|----------------------------------------|-----------------------------------------------------------------------------------|
| `Noxy.NET.PoE2ItemFilter.Domain`       | The filter model and the compiler that writes the `.filter` text                  |
| `Noxy.NET.PoE2ItemFilter.Application`  | The interfaces the app needs (`IFilterStore`, `IFileDialogs`, `IBaseTypeCatalog`) |
| `Noxy.NET.PoE2ItemFilter.Persistence`  | The base types of the game, in a SQLite database built by migrations              |
| `Noxy.NET.PoE2ItemFilter.Storage`      | Filters as JSON files, and the recovery copy of the open filter                   |
| `Noxy.NET.PoE2ItemFilter.Presentation` | State (Fluxor), effects, and the recovery watcher                                 |
| `Noxy.NET.PoE2ItemFilter.WindowsApp`   | The MAUI Blazor host, the screens and the Windows file dialogs                    |

The shared libraries are in `Shared/` at the repository root.

## Recovery

While a filter is open, a copy is written to `recovery/recovery.json` in the app data folder after a second without changes. It is removed after a successful JSON export, or when you choose Restore or Discard at the next start.

## Updating the game data

The base types live in `gamedata.db` in the app data folder. The app builds and updates it at start from the migrations in `Noxy.NET.PoE2ItemFilter.Persistence/Migrations`; it holds nothing of the user's, so it can be deleted at any time.

A game patch is one new file there, with the current date and time in the `Migration` attribute:

```csharp
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Noxy.NET.PoE2ItemFilter.Persistence.Changes;

namespace Noxy.NET.PoE2ItemFilter.Persistence.Migrations;

[DbContext(typeof(GameDataContext))]
[Migration("20270115120000_Patch05")]
public class Patch05 : GameDataMigration
{
    protected override void Describe(GameDataChangeList changes)
    {
        changes.Add("Weapons: Bows", "Storm Bow");
        changes.Rename("Crude Bow", "Rough Bow");
        changes.Deprecate("Shortbow", patch: "0.5", replacedBy: "Storm Bow");
        changes.Deprecate("Warden Bow", patch: "0.5");
    }
}
```

- `Add` puts a base type in a picker category (a new category name makes a new category). Adding an existing one puts it in a second category.
- `Rename` keeps its ID, so filters follow along without a change.
- `Deprecate` never deletes. Filters that use it show a warning, and compiling leaves it out.
- `MarkUndroppable("Omen of Chaotic Rarity")` is for an item that is still in the game but that the environment never drops, so it is only there if a player drops it. Unlike `Deprecate` it is still matched when compiling and gives no warning; the picker hides it, and a category with nothing else, while "Hide items that do not drop" is ticked, which it is by default.
- `MoveCategory("Weapons: Daggers", after: "Weapons: Claws")` puts a category right after another in the picker. A new category goes last until it is moved, so move it next to its relatives.

Run the tests afterwards: they replay every patch and fail on a name that does not exist. If they say a new name gets the ID of an older base type (one that was renamed or removed), pass `idSource: "<name> 2"` to `Add`.

## Accounts

Accounts are on the login server (`Noxy.NET.Accounts/README.md`): add Magpie there as an app with the key `magpie` and a secret, and give the filter server the same secret, kept outside the repository:

```
dotnet user-secrets set "Accounts:Secret" "<the app's secret>" --project Noxy.NET.PoE2ItemFilter/Noxy.NET.PoE2ItemFilter.API
```

In Development the server looks for the login server at `http://localhost:5194/apps/magpie`. A deployed server takes `Accounts__Address` (ending in `/apps/magpie`) and `Accounts__Secret` in its env file; the deploy tool's setup writes them. Who may sign up, roles and invite mails are all set on the login server. Signing in with Google needs Magpie's Google client ID in the login server's `Google:ClientIdList`.

## Publish

Needs the .NET 11 SDK with the MAUI workloads installed:

```
dotnet publish Noxy.NET.PoE2ItemFilter/Noxy.NET.PoE2ItemFilter.WindowsApp/Noxy.NET.PoE2ItemFilter.WindowsApp.csproj -c Release -f net11.0-windows10.0.19041.0 -r win-x64 --self-contained -o <output folder>
```

The folder then holds `Magpie.exe`.
