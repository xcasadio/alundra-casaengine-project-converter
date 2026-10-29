import json, glob, re, collections
D = r"D:/development/repo/alundra-casaengine-project-converter/data-extracted/data"
g = json.load(open(D + '/map_alundra.json', encoding='utf-8-sig'))
grec = g['SpriteInfo']['SpriteRecords']
bal = json.load(open(D + '/BALANCE.BIN.json', encoding='utf-8-sig'))['EntriesBySpriteIndex']
chains = sum(1 for x in bal if x and x.get('NextLevel'))
print("balance entries with NextLevel chain:", chains)
files = [f for f in glob.glob(D + "/map_*.json") if re.search(r'map_(\d+)\.json$', f)]
def hdr(r): return r['Header'] if r else None
res = collections.Counter(); bytype = collections.defaultdict(collections.Counter)
tot = collections.Counter()
rows = []
for f in files:
    mid = int(re.search(r'map_(\d+)\.json$', f).group(1))
    d = json.load(open(f, encoding='utf-8-sig'))
    recs = d['SpriteInfo']['SpriteRecords'] or []
    ents = (d['SpriteInfo']['Entities'] or {}).get('Entities') or []
    for e in ents:
        if not e: continue
        idx = e['SpriteTableIndex']; mp = bool(e['SpriteDirection'] & 0x80)
        rec = (recs[idx] if idx < len(recs) else None) if mp else (grec[idx] if idx < len(grec) else None)
        if not rec: tot['norec'] += 1; continue
        h = rec['Header']
        flags = h['MoreFlags'] | (h['CanPickup'] << 8) | (h['FlagsPortraitShadowType'] << 16)
        stype = idx | (0x100 if mp else 0)
        b = bal[stype] if stype < len(bal) else None
        resp = b['DamageResponses'][10] if b else None
        classa = bool(flags & 1)
        tot['all'] += 1
        if not classa: continue
        tot['classA'] += 1
        tot['classA_mappage' if mp else 'classA_global'] += 1
        immune = resp is not None and (resp & 0xC0) == 0x80
        key = ('immune' if immune else 'pullable')
        res[key] += 1
        grav = bool(flags & 0x100); nos = bool(flags & 0x2000)
        rows.append((mid, stype, mp, immune, resp, b['MaxHp'] if b else None, grav, nos, flags))
        bytype[stype][key] += 1
print(dict(tot)); print(dict(res))
print("distinct ClassA types:", len(bytype), "; pullable types:", len([t for t, c in bytype.items() if c['pullable']]))
print("pullable placements by page: map", sum(1 for r in rows if not r[3] and r[2]), "global", sum(1 for r in rows if not r[3] and not r[2]))
print("immune placements by page: map", sum(1 for r in rows if r[3] and r[2]), "global", sum(1 for r in rows if r[3] and not r[2]))
# objects (not enemies) among pullable: MaxHp small? list types with maxhp<=1
obj = collections.Counter((r[1], r[5]) for r in rows if not r[3] and r[5] is not None and r[5] <= 1)
print("pullable with MaxHp<=1:", obj.most_common(10), sum(obj.values()))
print("gravity among pullable", sum(1 for r in rows if not r[3] and r[6]), "NoObstacleSlide among pullable", sum(1 for r in rows if not r[3] and r[7]))
print("gravity among all classA", sum(1 for r in rows if r[6]), "NOS among all classA", sum(1 for r in rows if r[7]))
json.dump(rows, open('f42_rows.json', 'w'))
