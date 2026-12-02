# Fill the gaps + groups (asked 2026-12-02)

User: "fais tout, Grand Nord compris (sauf compétences et événements). Regroupe un maximum, les groupes
cliquables pour les ouvrir à partir d'une case."

Legend: [x] done · [~] written, builds, not yet tested in game · [ ] open

## 0. Data
- [x] Re-extract after the 1.0.30 update (Unity 6000.0.85f2): gamedata.json, locations.json
- [x] Extract what the new links need (egg hatching, growing up, boss phases, ...)

## 1. Missing content (graph.py, then LiveBuilder merges the new kinds of option from the shipped tree)
- [~] Ships, cart, functional pieces, pieces that use a material nothing else uses
- [~] Every other build piece (walls, furniture, decor): possible now that they are grouped
- [~] Chickens: egg -> chick -> hen -> chicken meat / honey glazed chicken
- [~] Hildir quests: bosses of the quest locations, their chests, keys, trophies; trader items after them
- [~] Bog Witch (Kvastur) and her trophy
- [~] Deep North: creatures, Frozen King phases, its drops, Frostfire / Thunderblood weapons, crown, ...
- [~] Fireworks (via Hildir 3); blue mushroom, bone bolts, red pot shards: no source (see below)
- [~] Creature variants (_nochest, _sleeping, (1)...) count as their base creature
- [x] Audit again: list what is still missing and why

## 2. Groups (mod window)
- [~] Siblings of the same kind (same parent, same piece category / item type, ≥3) become one tile
- [~] Tile: icon of a member, count done/total, state from its members
- [~] Click opens the group (members hang off the tile), click again closes it
- [~] Search / jump to a member opens its group
- [~] Detail panel for a group: its members, done or not

## 3. Ship
- [~] Deploy dev, test in game (user): group badge crash fixed (Image + text on one GameObject)
- [x] 0.3.0 committed, pushed, published on Thunderstore (2026-12-03)
- [x] Web page (okosaga.html) regenerated

## Still missing (the game files say nothing more)
- Fallen Warrior: no spawner, location or event places it -> Frostfire / Thunderblood essences and the
  24 gold weapon variants + Echo Spike / Thunderblood staff stay out
- Wolf claw (Flesh Rippers), blue mushroom, red pot shards, bone ballista bolts, ice skates/shoes, angler fish,
  void ghost (Void knife), Frysling, cave leech, Goblin gem: no placed source
- Unused / cut: Hildir's keys (their chests are never placed), larva, mist torch, white deer (its only spawn is
  disabled), cheat items, old iron/flametal ore
- Also new: conversions now need their fuel (coal, frozen fuel...)
