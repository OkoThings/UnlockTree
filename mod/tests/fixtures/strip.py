"""Make the tests' fixture from the tree the mod dumps in DevMode: keep the structure (ids, kinds, options and
the kind of each way), drop the game's texts.
usage: python3 strip.py ~/.config/r2modmanPlus-local/Valheim/profiles/Narnia/BepInEx/config/unlocktree.tree.json tree.json"""
import json, sys

t = json.load(open(sys.argv[1]))
for n in t['nodes']:
    n['en'] = n['fr'] = None
    for o in n['options']:
        o['h'] = [{'t': h.get('t')} | ({'tier': h['tier']} if 'tier' in h else {}) for h in o['h']]
json.dump(t, open(sys.argv[2], 'w'), separators=(',', ':'), sort_keys=True)
print(sys.argv[2], len(t['nodes']), 'nodes')
