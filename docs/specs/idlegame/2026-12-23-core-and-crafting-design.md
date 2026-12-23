# Idle game: core and crafting (stages 1 and 2)

"IdleGame" is a working name. Lines marked **(my call)** were decided while writing and were not discussed; change any of them.

## Intent

A small game on the side. You check in when you feel like it, collect what was produced, upgrade, try new crafting combinations and explore what they give. It does not ask for daily chores and does not punish staying away.

The interesting part is discovery: the visible progression teaches patterns that help you guess the hidden recipes.

## Goals

- A Windows app backed by a server that is the only authority on what a player owns and produces.
- A server that does no work for a player who is away.
- Recipes and their outcomes are secret: they are never sent to the app.
- Room for trading later (stage 4) without rewriting the core.

## Not in this version

- Adventuring building, recipe fragments (stage 3).
- Market: buyout and raffle (stage 4). Everything except buildings will be sellable then.
- Dungeons (later). They will be idle too: set up, send off, collect.
- Sound, art beyond simple icons, animation.

## Anti-goals

- Anything the app can compute or report that changes what a player owns.
- A server that ticks.
- Waiting for numbers to go up with nothing to discover.

## Build order

The first slice is as basic as it gets: sign in, the main building on the grid, its free upgrade, one worker, and gold arriving in cycles. It proves the server, the settling and the app together. Everything else in this document follows in later slices, each
with its own plan.

## Approaches

The server follows Magpie's: ASP.NET API, SQLite, the shared account handling. The choice was what draws the game.

1. **MAUI Blazor Windows app, grid made of page elements.** Reuses login, controls and Fluxor; menus are quick; phone or web later is easy. Limited animation.
2. **The same, with the grid on a canvas (PixiJS).** Smoother and prettier; adds JavaScript and a bridge.
3. **Godot with C#.** Most game-like; no UI reuse.

**Chosen: 1.** The game is check-ins, menus and crafting, and dungeons are idle as well. The grid can move to a canvas later without touching the server or the menus.

## Projects

Under `Noxy.NET.IdleGame/`, following the layout of the other apps **(my call)**:

| Project              | Holds                                                                                          |
|----------------------|------------------------------------------------------------------------------------------------|
| `.Contract`          | Requests and responses shared by app and server                                                |
| `.Domain`            | Game rules, as functions of state, content and the current time. Referenced by the server only |
| `.ServerPersistence` | The database and its migrations                                                                |
| `.API`               | Endpoints, content loading                                                                     |
| `.Presentation`      | Fluxor state and effects                                                                       |
| `.WindowsApp`        | MAUI Blazor host and screens                                                                   |

Accounts use `Noxy.NET.Shared.Server*`, with email and Google sign-in as in Magpie. One account has one game.

## The game

### Grid

Unbounded in every direction. A building takes one cell. You can pan and zoom, and move a building for free. No demolishing and no bonuses from neighbours in this version **(my call)**.

### Opening (the tutorial)

You start with the main building at level 0, which produces nothing, and one worker. Upgrading it once is free, makes it produce gold and opens its worker slot. Placing the worker there ends the tutorial.

### Work cycles

Production happens in **cycles**. A cycle takes a set time and ends with a reward drawn from a **pool**: a list of items, each with a chance. A worker in a slot runs their own cycles.

- **Main building:** its pool holds only gold. It also runs a cycle of its own without a worker **(my call)**.
- **Gathering:** each worker slot is set to a **place to work** (a forest, a quarry), with its own cycle time and pool. There is no building cycle without a worker.

Rare finds are pool entries with a small chance. Items have a tier, resources included.

### Effects

Upgrading anywhere changes cycles through the same few kinds of effect:

- **What:** add an item to a pool, or raise the chance of a tier or item ("chance of a Tier 1 resource +50%").
- **How often:** shorter cycles.
- **How many:** a bigger amount, or a chance of double.

### Modifiers

Every effect that changes a number is one of three kinds of modifier, applied in this order:

1. **Flat:** added to the base value.
2. **Multiplicative:** percentages added together, then applied once. +50% and +50% is +100%.
3. **Exponential:** each multiplies on its own. +50% and +50% is 1.5 × 1.5 = 2.25.

`value = (base + flat) × (1 + sum of multiplicative) × product of (1 + each exponential)`

This holds for every number that modifiers touch, in this version and after. How it lands on each **(my call, the three lines)**:

- **Chance of a pool entry:** flat is percentage points. A modified entry gets exactly its calculated chance (10% with +50% is 15%), and the unmodified entries share what is left in their old proportions. If the modified ones pass 100% together, they are
  scaled down to 100%.
- **Cycle time:** flat takes seconds off the base time; the two percentage kinds raise **speed**, so time is divided by them (+50% turns 10 minutes into 6:40) and never reaches zero. A cycle never gets shorter than a minimum set in the content.
- **Amount and chance of double:** as written above. A chance of double starts at 0, so it takes a flat modifier before percentages do anything.

Effects come from a building's tree, a worker's level, and crafted upgrades in slots. New kinds of effect can be added later.

### Buildings

Higher levels of the main building unlock the recipes (blueprints) of other buildings. Each building has a level. Only producing buildings (main and gathering) have worker slots, upgrade slots and a tree **(my call)**; the slots grow with level.

- **Main building:** gold.
- **Gathering:** resources.
- **Workshop:** crafting and experimenting. Its level sets how many ingredient slots it has.

Placing and upgrading costs gold and resources. Each further building of one type costs more.

### Building trees

Each producing building has a tree of nodes bought with resources. A node gives effects, may require other nodes first, and requires a building level. A bought node is permanent. Progress belongs to **that building**, so two gathering buildings can be
specialised differently. The whole tree of an unlocked building type is visible **(my call)**.

### Workers

A worker is in one slot or idle. Workers have a level, which gives effects, and upgrade slots, and are upgraded with gold and resources. More workers are granted by main building levels **(my call)**; hiring comes later.

### Upgrades and tiers

Upgrades are crafted, have a tier (1, 2, 3 ...), and go into a slot on a building or a worker, matching what they are made for. They give effects; one in a building slot applies to all cycles in that building. Taking one out is free and returns it to the
inventory **(my call)**. Higher tiers come from better ingredients; a recipe may also use a lower-tier upgrade as an ingredient.

### What a recipe can make

Anything. A result has a kind, and new kinds can be added without changing how recipes, experiments or the recipe book work. This version has two: **upgrades** and **materials** (planks, iron bars), which further recipes can use, so discovery chains can be
several steps long. Later, a recipe may give another recipe, or other things. Buildings and workers come only from main building levels in this version **(my call)**.

### Experimenting and the recipe book

- You put items into the workshop's slots. Order does not matter; the same item may fill several slots. Each slot uses one bundle (10 of a resource or material, or 1 upgrade) **(my call)**.
- If the combination is a recipe, you get the result and it is added to your recipe book, from where you can craft it again.
- If not, you get back part of the bundle of each resource and material, and any upgrade, and are told when all but one slot matched a recipe **(my call)**.
- The server owner sets the refunded percentage (0 to 100) and whether a fraction is rounded up or down, in the server's configuration. The defaults are 50% and rounding down **(my call)**. Upgrades always come back whole **(my call)**.
- Crafting is instant **(my call)**.
- A few recipes are known from the start or come with building levels. They should show the pattern: if wood + stone makes a stone axe, then wood + iron is worth trying.

## Server

### Production without ticking

For each running cycle the server stores when it started. Any request that reads or changes a game first settles: it counts the cycles finished since then, draws their rewards, and keeps the unfinished one going. Then the change applies and counts from now.
Time is the server's clock.

- How often the player looks does not change what they can expect to get.
- After a long absence the rewards are drawn in bulk, so the work does not grow without bound.
- If something changes the cycle time, the unfinished cycle keeps the share it has done **(my call)**.
- A worker who is moved or taken out of a slot starts a fresh cycle; the unfinished one gives nothing **(my call)**.

There is no storage limit: resources, materials and upgrades pile up without end, and production never stops while you are away. Nothing a player has finished making or gathering is lost by being away or by having too much. Amounts are 64-bit whole numbers **(
my call)**.

### Actions

The app sends an intention (place, move, upgrade, buy a node, assign, slot, experiment, craft); the server settles, checks and applies it in one transaction and returns the new state. Two requests at once cannot spend the same thing twice, and a retried
request is not applied twice.

The app shows each cycle's progress and asks the server when one is due, at most once every few seconds **(my call)**. The progress bar is display only; amounts change only with a response.

The app needs the server; there is no offline play.

### Secrets

Recipes, buildings, trees, pools and costs are content files the server loads at start. The real files are kept outside the repository; the repository holds a small sample set for tests and development. The app receives only what this player has discovered or
unlocked: of pools, only those of places they can use and the items those can give them now. A failed experiment reveals nothing beyond the near-miss hint.

The real content files are not versioned by this repository, so they need their own backup.

### Ready for trading

Every worker and upgrade is its own record with an ID and an owner. Resources are amounts per player.

## Screens

- **Sign in** (shared account handling).
- **Grid:** the game's main screen, with a resource bar. Selecting a building opens a side panel: level and upgrade cost, its tree, worker slots with their cycle progress and pool, upgrade slots.
- **Workshop:** ingredient slots, what you own, the result, and the recipe book.
- **Workers:** list, level, upgrade slots, where each one is.

Controls come from `Noxy.NET.Shared.UI`; the repository's UI rules apply.

## Errors

The app shows the server's reason when an action is refused (not enough, slot taken) and reloads the state. When the server cannot be reached it says so and offers to retry; nothing is queued.

## Testing

Domain rules get unit tests with a controlled clock: settling over long gaps with a controlled random source, effects, costs, experiments. API tests cover double spending, retries, and that no response contains an undiscovered recipe.

## Left to the builder

Names of endpoints and tables, the look of the grid, all balance numbers, and a starter content set: three resources and one or two rare ones, the three buildings with places to work and a small tree each for the producing two, and about a dozen recipes,
several of them hidden.

Running the server locally is enough for this version; hosting it through `Noxy.NET.Deploy` comes afterwards **(my call)**.

## Built

**First slice (2026-12-23):** sign in with email and password or with Google, the main building on a fixed 5 by 5 field, its free upgrade, one worker, gold in cycles of 10 seconds. The projects are those listed above plus `.Storage` (the app's HTTP client).
The sign-in is the shared one (`docs/specs/shared/2026-12-23-shared-login-design.md`). `Noxy.NET.IdleGame/README.md` says how to run it.

Differences from the text above, to settle in a later slice:

- The server stores when each cycle started; cycle time and reward come from its settings, not yet from content files.
- Registration is open only in Development (mode `Open`, with the placeholder administrator `owner@localhost`, which the shared accounts require).
- The app's texts are in the components, not in a resource file.

Known minor issues, not fixed:

- A session that runs out says nothing about why the sign-in screen is back.
- A read can end the "busy" state early, polls can overlap, and "Try again" gives no sign that it did anything.
- A PC clock set back stalls the progress bars.
- A file dropped on the window can replace the app.
- The building icon is small.
- Test coverage of the first slice has gaps.
