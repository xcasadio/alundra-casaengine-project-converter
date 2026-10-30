"""mapdump.py <map id> : decodes every program of a map (own script of the h3e reading; uses the critic's my_maps for the opcode sizes parsed from the commit 1d3b049f)."""
import sys, json, os
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, 'h3critic', 'run'))
from my_maps import SIZES, DATA, programs, decode

mid = int(sys.argv[1])
d = json.load(open(DATA + 'map_%d.json' % mid, encoding='utf-8-sig'))
codes, tabs, offs = programs(d)
ents = d['SpriteInfo']['Entities']['Entities']
print('map', mid, 'bytecode', len(codes))
print('tables', tabs)
print('header', {k: v for k, v in d['Header'].items()} if isinstance(d['Header'], dict) else d['Header'])
print('Info', {k: v for k, v in d['Info'].items()} if isinstance(d['Info'], dict) else d['Info'])
for i, e in enumerate(ents):
    if e is None:
        continue
    print('record', i, json.dumps({k: e[k] for k in e if k not in ('MemoryAddress', '_10')}))
print()
for nm in 'ABCDEF':
    t = tabs[nm]
    for pi, off in enumerate(t):
        if off <= 0 or off >= len(codes):
            continue
        nxt = [o for o in offs if o > off]
        end = nxt[0] if nxt else len(codes)
        users = []
        key = {'A': 'EventCodesA_LoadIndex', 'B': 'EventCodesB_MapIndex', 'C': 'EventCodesC_TickIndex', 'D': 'EventCodesD_TouchIndex', 'E': 'EventCodesE_DeactivateIndex', 'F': 'EventCodesF_InteractIndex'}[nm]
        for i, e in enumerate(ents):
            if e is not None and (e[key] & 0x80) and (e[key] & 0x7F) == pi:
                users.append(i)
        print('program %s[%d] @%d..%d used by records %s' % (nm, pi, off, end, users))
        for (p, op, raw, name) in decode(codes, off, end):
            print('   %5d %02x %-44s %s' % (p, op, name, list(raw) if raw else ''))
