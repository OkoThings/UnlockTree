## 0.7.2

- Fixed: the Deep North showed as done without ever going there. Kills are recorded by creature name, and the
  Deep North's frozen greydwarfs and skeletons share their names with the ordinary ones.
- One rule for everything the save shows (known names and recipes, kills, trophies, loot): a fact several steps
  share only proves the easiest of them.

## 0.7.1

- Depth in the tree is now "bosses killed, then steps" instead of a boss counting as 100 steps: same tree today,
  but no crafting chain, however long, can ever outrank a boss.
- Internal: the page layout no longer needs the game to run, so it is covered by tests.

## 0.7.0

- **Resizable window**: drag its bottom-right corner (double-click it to reset). The size is kept in the config
  (`WindowScale`), and on big screens the window can now be made as large as you like.
- A boss kill counts as a big step in the tree: what comes after a boss (iron gear after the Elder, the feasts
  after the spices sold once the boss is down...) now hangs under that boss's branch instead of a crafting chain.
- Faster tree solving (one pass instead of repeated sweeps).

## 0.6.0

- The tree is built in game only, with one set of rules. What only the game files know (dungeon and location
  contents, boss altars, the Deep North gate) ships as data, no longer as a second, separately built tree.
- Fixed: the whole Bloodgold chain (Nord weapons and armour, casts, the smoker and its dishes...) was missing:
  its ore only comes from Deep North locations, behind a tier 6 pickaxe.
- Fixed: Yggdrasil shoots asked for a "pickaxe tier 4" (only bombs are); any tier 4 tool breaks them, axes included.
- Items added by other mods now take part in the tree.
- If the tree can't be built, the window says so (details in the BepInEx log) instead of showing an older tree.

## 0.5.1

- Code cleanup, no change in play: the window code split by concern, leftovers of the old group layout removed.
- Selecting a group from the details panel no longer redraws the page.
- DevMode logs where the tree built in game and the shipped one disagree.

## 0.5.0

- No default key any more: the inventory button opens the tree; set `ToggleKey` (e.g. F7) to get one.
- Clicking a step is instant (it no longer redraws the whole page).
- A trophy or loot several creatures give only proves the easiest of them: owning the Dvergr trophy no longer
  marks the Deep North prisoner (and the Bloodgold key behind it) as done.
- Wires and frames keep at least ~1.5 pixels when zoomed out: no more shimmering while panning.
- Group panels are 5 columns wide at most.
- Switching tabs keeps you in the same part of the game (same biome, nearest step) instead of going back to the start.
- A click anywhere on the tree outside an open group closes it.
- Feasts are on the Food & farming tab too.

## 0.4.2

- Search: picking a step that sits inside a group now selects it (its group opens, the view scrolls to it)
  instead of selecting another step.

## 0.4.1

- The mouse wheel zooms (no Ctrl needed); drag to move around the tree.

## 0.4.0

- Importance: every step shows how useful it is for getting other things (PageRank style: what needs it, and how
  useful those are in turn), from "Useless elsewhere" to "Essential", with its rank. "Unlocks" lists the most
  useful first.
- "All" tab: the whole tree on one page.
- Zoom: Ctrl + mouse wheel, around the mouse (20% to 150%).
- Groups open as a panel floating over the tree: the layout no longer moves. Esc or a click elsewhere closes it.
- Fix: a group tile's count crashed the drawing of the tree.
- Fix: group names used the wrong build-menu tab (Deep North pieces were called "Feasts").

## 0.3.0

- Every build piece, and much more content: chickens (egg, chick, hen), tamed animals breeding, Hildir's quests
  (bosses, chests, trophies, what she sells after each), the Bog Witch, Deep North (frost troll, the Frozen King's
  phases and drops, Crown of Valheim, frozen fuel), boss phases, bomb-made creatures, ballista cogwheels.
- Kilns and smelters now need their fuel.
- Groups: three or more steps of the same sort under one parent (walls of one material, a forge's armour...)
  are one stacked tile with a done/total count. Click it to open it, click again to close it; searching or
  jumping to a step inside opens its group.
- Right click or the mouse's back button goes back to the previous step.

## 0.2.2

- Fix: the wire to a group of steps no longer cuts through its parent's name.
- English screenshot in the README.

## 0.2.1

- Screenshot in the README; link to the source code on GitHub.

## 0.2.0

- Search box in the window header: finds any discovered step on every page (accents and case ignored,
  English names and game ids work too); click a result or press Enter to jump to it. Esc clears the search.
- Game hotkeys are ignored while typing in the search box.

## 0.1.1

- Inventory button: flat icon in the row's own colour, evenly spaced with every icon of the row (PVP switch included).
- Compact layout: groups of leaves in balanced rows of up to 5 (max 3 rows), Ocean always on top, roomier labels.

## 0.1.0

- First release: five theme pages, live tree with shipped fallback, hidden "?" steps, clickable details,
  multiplayer-aware progress, inventory button and F7 hotkey.
