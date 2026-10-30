import json, glob, collections, re
root = r'D:/development/repo/alundra-casaengine-project-converter/data-extracted/data'
files = [p for p in glob.glob(root + '/map_*.json') if re.search(r'map_(\d+)\.json$', p)]
files.sort(key=lambda s: int(re.search(r'map_(\d+)\.json$', s).group(1)))
cnt = collections.Counter()
maps_with = collections.defaultdict(set)
walk_cnt = collections.Counter()
for p in files:
    mid = int(re.search(r'map_(\d+)\.json$', p).group(1))
    d = json.load(open(p, encoding='utf-8'))
    for t in d['Map']['MapTiles']:
        gp = t['GroundProperty']
        s = (gp >> 1) & 7
        cnt[s] += 1
        maps_with[s].add(mid)
        walk_cnt[(s, t['Walkability'] & 0x1F)] += 1
print('cells by hero slope index ((GroundProperty >> 1) & 7):')
for s in sorted(cnt):
    print('  slope %d: %d cells in %d maps; maps %s' % (s, cnt[s], len(maps_with[s]), sorted(maps_with[s])[:20]))
print('gp raw values:')
raw = collections.Counter()
for p in files:
    d = json.load(open(p, encoding='utf-8'))
    for t in d['Map']['MapTiles']:
        raw[t['GroundProperty']] += 1
print(sorted(raw.items()))
