"""scan14.py - E20.h3e2 T0a: the sites of 0x87 / 0x95 that name the attack type index 3 (the bomb) on the map 14, and the entity records that run them.
Opcode sizes parsed from Alundra/Events/EventOpcodeSizeTable.cs. usage: python -B scan14.py <repo root>"""
import json
import re
import sys

root = sys.argv[1]
SIZES = {}
for line in open(root + '/Alundra/Events/EventOpcodeSizeTable.cs', encoding='utf-8'):
    m = re.search(r'\{ 0x([0-9A-Fa-f]{2}), new\((\d+), "([^"]*)"\)', line)
    if m:
        SIZES[int(m.group(1), 16)] = (int(m.group(2)), m.group(3))
d = json.load(open(root + '/data-extracted/data/map_14.json', encoding='utf-8-sig'))
ec = d['SpriteInfo']['EventCodes']
codes = ec['Codes']
tabs = {nm: ec['EventCodes%sTable' % nm] for nm in 'ABCDEF'}
offs = sorted({o for t in tabs.values() for o in t if o > 0})


def decode(start, end):
    p = start
    out = []
    end = min(end, len(codes))
    while p < end:
        op = codes[p]
        sz = SIZES.get(op, (0, ''))[0]
        if sz < 1 or p + sz > len(codes):
            break
        out.append((p, op, codes[p:p + sz]))
        p += sz
    return out


sites = []
for nm, t in tabs.items():
    for pi, off in enumerate(t):
        if off <= 0 or off >= len(codes):
            continue
        nxt = [o for o in offs if o > off]
        end = nxt[0] if nxt else len(codes)
        for (p, op, raw) in decode(off, end):
            if op == 0x87 and raw[2] == 3:
                sites.append((nm, pi, p, '0x87', list(raw)))
            if op == 0x95 and raw[9] == 3:
                sites.append((nm, pi, p, '0x95', list(raw)))
print('map 14: sites naming the attack type index 3: %d' % len(sites))
for s in sites:
    print('  table %s[%d] pc %d %s %s' % s)
ents = d['SpriteInfo']['Entities']['Entities']
keys = {'A': 'EventCodesA_InitIndex', 'B': 'EventCodesB_MapIndex', 'C': 'EventCodesC_TickIndex', 'D': 'EventCodesD_TouchIndex', 'E': 'EventCodesE_DeactivateIndex', 'F': 'EventCodesF_InteractIndex'}
print('entity record keys:', sorted(ents[0].keys()) if ents and ents[0] else None)
users = {}
for (nm, pi, p, op, raw) in sites:
    users.setdefault((nm, pi), []).append((p, op))
for i, e in enumerate(ents):
    if e is None:
        continue
    for nm, k in keys.items():
        if k in e and (nm, e[k]) in users:
            isglob = (e['SpriteDirection'] & 0x80) == 0
            print('  record %d (sprite table index %s, %s page, pos %s,%s) runs %s[%d]: %s' % (i, e['SpriteTableIndex'], 'global' if isglob else 'map', e['XPos'], e['YPos'], nm, e[k], users[(nm, e[k])]))
