"""Census of ground-property (GP) cells per map from the raw extracted maps (data-extracted/data/map_N.json).
Slope_18c = ((GP << 8) & 0xE00) >> 9 for the minimum over the four corners (Alundra/Physics/TerrainProbe.cs:44-65),
so slope 3 = GP in {6, 7}.  Read-only."""
import json, glob, os, re, collections
root = r"D:/development/repo/alundra-casaengine-project-converter/data-extracted/data"
pat = re.compile(r'^map_(\d+)\.json$')
files = []
for p in glob.glob(root + "/map_*.json"):
    m = pat.match(os.path.basename(p))
    if m:
        files.append((int(m.group(1)), p))
files.sort()
res = {}
allgp = collections.Counter()
for mid, f in files:
    d = json.load(open(f, encoding='utf-8'))
    m = d['Map']
    tiles = m['MapTiles']
    W = m['Width']; H = m['Height']
    c = collections.Counter()
    for t in tiles:
        c[t['GroundProperty']] += 1
    allgp.update(c)
    s3 = sum(v for k, v in c.items() if ((k << 8) & 0xE00) >> 9 == 3)
    if s3:
        res[mid] = {'W': W, 'H': H, 'n': len(tiles), 'gp': {k: v for k, v in sorted(c.items()) if ((k << 8) & 0xE00) >> 9 == 3}, 'all': dict(sorted(c.items()))}
print("maps read:", len(files))
print("global GroundProperty distribution:", dict(sorted(allgp.items())))
print("maps with slope-3 cells:", len(res))
for mid, r in res.items():
    print(mid, r['W'], r['H'], r['gp'])
json.dump(res, open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'gp_census.json'), 'w'), indent=1)
