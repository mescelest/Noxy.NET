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

## Email invites

The server can email each invite code to the person invited. Without these settings it sends nothing, and you pass the code on yourself.

Add the lines to the server's secrets file, `/etc/magpie.env` (the name follows the service name you set up with):

```
Mail__Host=smtp.example.com
Mail__Port=587
Mail__Username=you@example.com
Mail__Password="your SMTP password"
Mail__From=noreply@example.com
Mail__ServerAddress=https://magpie.example.com
```

- `Mail__Host` and `Mail__From` are needed. `Mail__Username` and `Mail__Password` go together, or are both left out.
- `Mail__Port` is 587 unless your provider says otherwise. 465 connects with TLS from the start; any other port must support STARTTLS. Mail is never sent unencrypted.
- `Mail__ServerAddress` is optional: it is written in the mail so the person knows what to type in the app.
- Put a password with spaces or `#` in double quotes.

Then restart the server: `sudo systemctl restart magpie`. It does not start if the settings are only half filled in, and its log (`journalctl -u magpie`) says what is missing.

Your sender's domain must allow the provider to send for it: add the SPF and DKIM records the provider gives you to the domain's DNS. Without them the mails are likely to be marked as spam or refused.

## Publish

Needs the .NET 11 SDK with the MAUI workloads installed:

```
dotnet publish Noxy.NET.PoE2ItemFilter/Noxy.NET.PoE2ItemFilter.WindowsApp/Noxy.NET.PoE2ItemFilter.WindowsApp.csproj -c Release -f net11.0-windows10.0.19041.0 -r win-x64 --self-contained -o <output folder>
```

The folder then holds `Magpie.exe`.
