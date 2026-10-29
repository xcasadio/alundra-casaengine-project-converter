import json, glob, re, collections
D = r"D:/development/repo/alundra-casaengine-project-converter/data-extracted/data"
g = json.load(open(D + '/map_alundra.json', encoding='utf-8-sig'))
grec = g['SpriteInfo']['SpriteRecords']
glob_place = collections.Counter(); glob_maps = collections.defaultdict(set)
mp_place = collections.Counter()
enabled0 = 0
files = [f for f in glob.glob(D + "/map_*.json") if re.search(r'map_(\d+)\.json$', f)]
n_all = 0
for f in files:
    mid = int(re.search(r'map_(\d+)\.json$', f).group(1))
    d = json.load(open(f, encoding='utf-8-sig'))
    ents = (d['SpriteInfo']['Entities'] or {}).get('Entities') or []
    for e in ents:
        if not e: continue
        n_all += 1
        if e['SpriteDirection'] & 0x80:
            mp_place[e['SpriteTableIndex']] += 1
        else:
            glob_place[e['SpriteTableIndex']] += 1; glob_maps[e['SpriteTableIndex']].add(mid)
print("placements total", n_all, "map-page", sum(mp_place.values()), "global-page", sum(glob_place.values()))
print("global-page placements by index:", sorted(glob_place.items())[:60])
for k in (23, 24, 154, 20, 21, 22, 17, 16):
    print(" global idx", k, glob_place.get(k, 0), sorted(glob_maps.get(k, []))[:10])
json.dump({str(k): v for k, v in glob_place.items()}, open('glob_place.json', 'w'))
