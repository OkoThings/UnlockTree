# Unlock Tree

A Minecraft-style advancement tree for **Valheim**, built from the game's real requirements: recipes,
crafting stations and their upgrades, tool tiers, creature drops, bosses and biomes. Undiscovered steps stay
hidden as **?** until you get close to them.

![Unlock Tree in game](docs/screenshot.png)

- **Mod**: [OkoThings/UnlockTree on Thunderstore](https://thunderstore.io/c/valheim/p/OkoThings/UnlockTree/).
  Install it with r2modman / Thunderstore Mod Manager, then open it with the inventory button (or a key set in `ToggleKey`).
- **This repository** holds the mod's source (`mod/`) and the Python tools (`tools/`) that read the game's
  asset files and build the requirement tree the mod ships: its fallback, and the source of what only the
  asset files tell (world locations, boss altars, dungeon chests).

## Features

- Five pages: Exploration, Crafting, Building, Combat, Food & farming (a step can be on several).
- No spoilers: done and available steps are shown, everything further is a **?**.
- Details for every step: each way to get it, with amounts and ✓ for what you already have, and everything
  it unlocks. Names are clickable.
- Search across every page (accents and case ignored).
- Multiplayer aware: bosses killed by anyone in the world count, and steps your friends must have done are
  marked *done in the world*.
- The tree is built live from the running game, so it follows game updates. If that fails, the mod falls
  back to the tree shipped inside it and logs why.
- Uses the game's own icons, fonts and translations; the mod's own text is in English and French.

## Repository layout

| Path | What it is |
|---|---|
| `mod/` | The BepInEx mod (C#, net472, depends on Jötunn) |
| `mod/src/Tree.cs`, `LiveBuilder.cs`, `Provider.cs` | The tree: shipped one, built live from the game, which one is used |
| `mod/src/Progress.cs`, `Importance.cs` | What the player has done; how useful each step is |
| `mod/src/Themes.cs`, `View.cs`, `Groups.cs`, `Layout.cs` | Pages: what's on each, group tiles, placement |
| `mod/src/Window*.cs`, `Style.cs`, `Icons.cs`, `Text.cs` | The window: tree drawing, details panel, search, navigation |
| `mod/package/` | Thunderstore manifest, README, changelog, icon |
| `tools/extract.py`, `tools/extract_locations.py` | Read the game install (UnityPy) into JSON |
| `tools/graph.py` | Turns the extracted data into the requirement graph |
| `tools/export_mod.py` | Exports that graph as the tree embedded in the mod |
| `mod/tests/` | xUnit tests (net8) for the parts that don't need the game |
| `tasks/` | Roadmap |

Extracted game data and icons are not in the repository (they're the game's assets). Regenerate them from
your own install.

## Building

Needs [uv](https://docs.astral.sh/uv/), the .NET SDK, Valheim and an r2modman profile with
BepInExPack_Valheim and Jötunn (the build references the game's and the profile's DLLs).

```sh
# 1. game data (once per game update)
G=~/.local/share/Steam/steamapps/common/Valheim
cd tools
uv run extract.py "$G" gamedata.json            # also writes gamedata_loc.json
uv run extract_locations.py "$G" locations.json
cd ..

# 2. the mod
cd mod
./deploy.sh        # export the tree (tools/export_mod.py), build + install into the profile (BepInEx/plugins)
./deploy.sh dev    # or: hot-reload install (BepInEx/scripts, reload with F6 via BepInEx ScriptEngine)
./pack.sh          # Thunderstore zip in mod/dist/
```

Tests (no game needed: the tree solver, importance, shared drops, grid sizes, on the shipped tree):

```sh
mod/test.sh        # exports the tree, then dotnet test mod/tests
```

The profile defaults to r2modman's `Narnia` profile; set `PROFILE=/path/to/profile` to use another one.

## Configuration (in game)

`BepInEx/config/okothings.unlocktree.cfg`: `ToggleKey` (none by default), `InventoryButtonOffset`, and `Dev.DevMode`,
which adds an **Arrange** tool to lay out the pages by hand (saved to `unlocktree.layout.json`, shipped
inside the mod by `deploy.sh` / `pack.sh`), logs the time of each full redraw, and logs where the live tree
and the shipped one disagree (`Live vs shipped tree` in the BepInEx log).

## License

[MIT](LICENSE) for the code in this repository. Valheim, its data and its assets belong to Iron Gate AB;
none of them are included here.
