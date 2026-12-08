# Unlock Tree

A Minecraft-style advancement tree for **Valheim**, built from the game's real requirements: recipes,
crafting stations and their upgrades, tool tiers, creature drops, bosses and biomes. Undiscovered steps stay
hidden as **?** until you get close to them.

![Unlock Tree in game](docs/screenshot.png)

- **Mod**: [OkoThings/UnlockTree on Thunderstore](https://thunderstore.io/c/valheim/p/OkoThings/UnlockTree/).
  Install it with r2modman / Thunderstore Mod Manager, then open it with the inventory button (or a key set in `ToggleKey`).
- **This repository** holds the mod's source (`mod/`) and the Python tools (`tools/`) that read from the
  game's asset files what the running game doesn't load: the contents of world locations, dungeons and
  boss altars. They ship inside the mod as raw data.

## Features

- Five pages: Exploration, Crafting, Building, Combat, Food & farming (a step can be on several).
- No spoilers: done and available steps are shown, everything further is a **?**.
- Details for every step: each way to get it, with amounts and ✓ for what you already have, and everything
  it unlocks. Names are clickable.
- Search across every page (accents and case ignored).
- Multiplayer aware: bosses killed by anyone in the world count, and steps your friends must have done are
  marked *done in the world*.
- The tree is built in game from the game's own data, so it follows game updates and includes items added
  by other mods. If that fails, the window says so and the BepInEx log tells why.
- Uses the game's own icons, fonts and translations; the mod's own text is in English and French.

## Repository layout

| Path | What it is |
|---|---|
| `mod/` | The BepInEx mod (C#, net472, depends on Jötunn) |
| `mod/src/LiveBuilder.cs`, `Rules.cs` | Builds the tree in game: every rule of what needs what |
| `mod/src/Tree.cs`, `Provider.cs` | The tree and its solver (depth, parent); building it once per session |
| `mod/src/Progress.cs`, `Importance.cs` | What the player has done; how useful each step is |
| `mod/src/Themes.cs`, `View.cs`, `Groups.cs`, `Layout.cs` | Pages: what's on each, group tiles, placement |
| `mod/src/Window*.cs`, `Style.cs`, `Icons.cs`, `Text.cs` | The window: tree drawing, details panel, search, navigation |
| `mod/package/` | Thunderstore manifest, README, changelog, icon |
| `tools/extract.py`, `tools/extract_locations.py` | Read the game install (UnityPy) into JSON |
| `tools/export_world.py` | Exports location contents, boss altars and names as `worlddata.json`, embedded in the mod |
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
./deploy.sh        # export worlddata.json (tools/export_world.py), build + install into the profile (BepInEx/plugins)
./deploy.sh dev    # or: hot-reload install (BepInEx/scripts, reload with F6 via BepInEx ScriptEngine)
./pack.sh          # Thunderstore zip in mod/dist/
```

Tests (no game needed): the rules, the solver and importance, on a tree built in game and saved as
`mod/tests/fixtures/tree.json` (with DevMode on, the mod writes it to `BepInEx/config/unlocktree.tree.json`).

```sh
mod/test.sh        # dotnet test mod/tests
```

The profile defaults to r2modman's `Narnia` profile; set `PROFILE=/path/to/profile` to use another one.

## Configuration (in game)

`BepInEx/config/okothings.unlocktree.cfg`: `ToggleKey` (none by default), `WindowScale` (also set by dragging the window's corner), `InventoryButtonOffset`, and `Dev.DevMode`,
which adds an **Arrange** tool to lay out the pages by hand (saved to `unlocktree.layout.json`, shipped
inside the mod by `deploy.sh` / `pack.sh`), logs the time of each full redraw, and saves the tree it built to
`BepInEx/config/unlocktree.tree.json`.

## License

[MIT](LICENSE) for the code in this repository. Valheim, its data and its assets belong to Iron Gate AB;
none of them are included here.
