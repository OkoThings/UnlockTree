"""Export what the mod cannot read from the running game: the contents of world locations and dungeons.

usage (from tools/): uv run export_world.py ../mod/worlddata.json

The mod builds the whole tree in game (mod/src/LiveBuilder.cs) from the loaded prefabs. Locations (dungeons,
ruins, boss altars, the Deep North) are only loaded when a player comes near them, so what they hold is read
here from the asset files (extract.py, extract_locations.py) and shipped inside the mod as raw facts. No rule
is applied here: the mod turns these facts into tree options with the same rules as everything else.

Output:
  locations: [{name, biomes, keys, spawn: [{mob, gkey}], pick: [{src, name, items}], loot: [{src, items}],
               breaks: [{src, name, tier, mods, tree, items}]}]   biomes and door keys already resolved
  altars:    {boss prefab: {item, count, biomes}}                  the offering that summons each boss
  gates:     [{key, item, count, token}]                           altars that open a door (Deep North gate)
  names:     {token: [en, fr]}                                     both languages, for searching either
"""
import collections, json, os, re, sys

HERE = os.path.dirname(os.path.abspath(__file__))
BIOMES = [(1, 'Meadows'), (8, 'BlackForest'), (2, 'Swamp'), (4, 'Mountain'), (16, 'Plains'),
          (256, 'Ocean'), (512, 'Mistlands'), (32, 'AshLands'), (64, 'DeepNorth')]
FOLDER = {'Meadows': 'Meadows', 'BlackForest': 'BlackForest', 'Swamp': 'Swamp', 'Mountains': 'Mountain',
          'Plains': 'Plains', 'Heath': 'Plains', 'Mistlands': 'Mistlands', 'Ashlands': 'AshLands', 'DeepNorth': 'DeepNorth'}
# boss altar location -> boss: the altar's biome is the boss's biome (and orders the biomes)
ALTAR = {'Eikthyrnir': 'Eikthyr', 'GDKing': 'gd_king', 'Bonemass': 'Bonemass', 'Dragonqueen': 'Dragon',
         'GoblinKing': 'GoblinKing', 'Mistlands_DvergrBossEntrance1': 'SeekerQueen', 'FaderLocation': 'Fader',
         'group:dn_boss': 'FrozenKing'}
DAMAGE = ('m_blunt', 'm_slash', 'm_pierce', 'm_chop', 'm_pickaxe')


def bits(mask): return [b for bit, b in BIOMES if mask & bit]
def lname(path): return path.rsplit('/', 1)[1].rsplit('.', 1)[0]


def main(out):
    d = json.load(open(os.path.join(HERE, 'gamedata.json')))
    loc = json.load(open(os.path.join(HERE, 'gamedata_loc.json')))
    L = json.load(open(os.path.join(HERE, 'locations.json')))

    # ---- biome of each location: world generation tables, else the asset folder ----
    loc_biomes = {}
    for w in d['worldgen']:
        for v in w['data']['m_locations']:
            if not v.get('m_enable'): continue
            for k in (v['m_prefabName'], v.get('m_name'), 'group:' + v['m_group'] if v.get('m_group') else None):
                if k: loc_biomes.setdefault(k, set()).update(bits(v['m_biome']))
    # folders whose locations are mostly missing from the world tables (the Deep North in this build):
    # there the asset folder is the only biome information the files give
    in_folder, in_tables = collections.Counter(), collections.Counter()
    for path in {r['loc'] for r in L if '/Locations/' in r['loc']}:
        f = path.split('/Locations/')[1].split('/')[0]
        in_folder[f] += 1; in_tables[f] += lname(path) in loc_biomes
    def folder_biome(path):
        m = re.search(r'/Locations/([^/]+)/', path)
        f = m.group(1) if m else None
        return {FOLDER[f]} if f in FOLDER and in_tables[f] < in_folder[f] / 2 else set()
    # dungeon rooms: their biome and door keys come from the dungeons that use their theme
    loc_keys, theme_b, theme_k = {}, {}, {}
    for r in L:
        if r['kind'] == 'door' and r['data'].get('m_keyItem'):
            loc_keys.setdefault(lname(r['loc']), set()).add(r['data']['m_keyItem'])
    for r in L:
        if r['kind'] == 'dungeon' and '/Locations/' in r['loc']:
            n = lname(r['loc']); th = r['data']['m_themes']
            for bit in range(32):
                if th & (1 << bit):
                    theme_b.setdefault(1 << bit, set()).update(loc_biomes.get(n) or folder_biome(r['loc']))
                    theme_k.setdefault(1 << bit, set()).update(loc_keys.get(n, ()))
    room_theme = {lname(r['loc']): r['data']['m_theme'] for r in L if r['kind'] == 'room'}
    def place(path):
        n = lname(path)
        if '/Rooms/' in path:
            th = room_theme.get(n, 0); bs, ks = set(), set()
            for bit, b in theme_b.items():
                if th & bit: bs |= b; ks |= theme_k.get(bit, set())
            return bs, ks
        return loc_biomes.get(n) or folder_biome(path), loc_keys.get(n, set())

    # ---- contents of each location ----
    dod = {o['prefab']: o['data'].get('m_dropWhenDestroyed') for o in d['dropondestroyed'] if o['prefab']}
    loc_dod = {(r['loc'], r['prefab']): r['data'] for r in L if r['kind'] == 'dropondestroyed'}
    def drops(table): return [e['m_item'] for e in (table or {}).get('m_drops', []) if e.get('m_item')]
    locs = {}
    def entry(path):
        if path not in locs:
            bs, ks = place(path)
            locs[path] = dict(name=lname(path), biomes=sorted(bs), keys=sorted(ks), spawn=[], pick=[], loot=[], breaks=[])
        return locs[path]
    def add(lst, x):
        if x not in lst: lst.append(x)
    for r in L:
        x, p, kind = r['data'], r['prefab'], r['kind']
        if kind == 'creaturespawner' and x.get('m_creaturePrefab'):
            e = entry(r['loc']); c = x['m_creaturePrefab']
            add(e['spawn'], dict(mob=c, gkey=x.get('m_requiredGlobalKey') or None))
            its = drops(dod.get(c))      # e.g. a spawner that is itself a breakable thing
            if its: add(e['breaks'], dict(src=c, name=None, tier=0, mods=None, tree=False, items=its))
        elif kind == 'spawnarea':
            e = entry(r['loc'])
            for s in x.get('m_prefabs') or []:
                if s.get('m_prefab'): add(e['spawn'], dict(mob=s['m_prefab'], gkey=None))
        elif kind == 'pickable':
            its = [x.get('m_itemPrefab')] + drops(x.get('m_extraDrops'))
            its = [i for i in its if i]
            if its: add(entry(r['loc'])['pick'], dict(src=p, name=x.get('m_overrideName') or None, items=its))
        elif kind == 'container' and isinstance(x.get('m_defaultItems'), dict):
            its = drops(x['m_defaultItems'])
            if its: add(entry(r['loc'])['loot'], dict(src=p, items=its))
        elif kind == 'breakable':
            its = []
            for k in ('m_dropItems', 'm_dropWhenDestroyed'):
                if isinstance(x.get(k), dict): its += drops(x[k])
            dd = loc_dod.get((r['loc'], p))
            if dd: its += drops(dd.get('m_dropWhenDestroyed'))
            if isinstance(x.get('m_spawnWhenDestroyed'), str): its.append(x['m_spawnWhenDestroyed'])
            its = sorted(set(its))
            if not its: continue
            mods = x.get('m_damageModifiers') or x.get('m_damages') or None
            add(entry(r['loc'])['breaks'], dict(src=p, name=x.get('m_name') or None, tier=x.get('m_minToolTier', 0) or 0,
                                                mods={k[2:]: mods.get(k, 0) for k in DAMAGE} if mods else None,
                                                tree='m_trunk' in x or 'm_subLogPrefab' in x, items=its))
    locations = [v for v in locs.values() if v['biomes'] and (v['spawn'] or v['pick'] or v['loot'] or v['breaks'])]

    # ---- boss altars and gates ----
    chars = {c['prefab'] for c in d['character'] if c['prefab']}
    stands = d.get('itemstand', []) + [r for r in L if r['kind'] == 'itemstand']
    altars, gates = {}, []
    for o in d['offering'] + [r for r in L if r['kind'] == 'offering']:
        x = o['data']
        if x.get('m_bossPrefab') in chars and x['m_bossPrefab'] not in altars:
            if x.get('m_bossItem'): it, n = x['m_bossItem'], x['m_bossItems']
            elif x.get('m_useItemStands'):
                st = [s for s in stands if s['prefab'] and s['prefab'].startswith(x.get('m_itemStandPrefix') or '~')]
                if not st: continue
                it, n = st[0]['data']['m_supportedItems'][0], len({s['prefab'] for s in st})
            else: continue
            altars[x['m_bossPrefab']] = dict(item=it, count=n, biomes=[])
        elif x.get('m_setGlobalKey') and x.get('m_bossItem') and all(g['key'] != x['m_setGlobalKey'] for g in gates):
            gates.append(dict(key=x['m_setGlobalKey'], item=x['m_bossItem'], count=x['m_bossItems'], token=x.get('m_name')))
    for l, boss in ALTAR.items():
        if boss in altars: altars[boss]['biomes'] = sorted(loc_biomes.get(l, ()))

    # ---- names in both languages ----
    tokens = set()
    for i in d['item']: tokens.add((i['shared'] or {}).get('m_name'))
    for o in d['piece'] + d['character']: tokens.add(o['data'].get('m_name'))
    for g in gates: tokens.add(g['token'])
    tokens |= {'$biome_' + b.lower() for _, b in BIOMES}
    names = {}
    for t in tokens:
        if t and t.startswith('$') and t[1:] in loc:
            e = loc[t[1:]]
            en, fr = (e.get('en') or '').strip(), (e.get('fr') or e.get('en') or '').strip()
            if en: names[t] = [re.sub(r'<[^>]+>', '', en), re.sub(r'<[^>]+>', '', fr)]

    json.dump(dict(version=1, locations=locations, altars=altars, gates=gates, names=names), open(out, 'w'),
              ensure_ascii=False, separators=(',', ':'))
    print(f'{out}: {len(locations)} locations, {len(altars)} altars, {len(gates)} gates, {len(names)} names, '
          f'{os.path.getsize(out) // 1024} KB')


if __name__ == '__main__':
    main(sys.argv[1])
