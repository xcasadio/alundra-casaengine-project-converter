"""scan_bushes.py : per map, the number of cells whose Walkability has the cuttable bit 0x02 (CellStore.CuttableWalkabilityBit), the chain maps first.  Own script of the h3e reading."""
import sys, os, json, glob, re
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, 'h3critic', 'run'))
from my_maps import DATA
CHAIN = [389, 390, 476, 478, 392, 391, 416, 163, 162, 165, 164, 172, 169, 170, 171, 173, 174, 175, 10, 179, 176, 177, 178, 180, 181, 182, 135, 183, 184, 185]
res = {}
for f in glob.glob(DATA + 'map_*.json'):
    mm = re.search(r'map_(\d+)\.json$', f)
    if not mm:
        continue
    mid = int(mm.group(1))
    d = json.load(open(f, encoding='utf-8-sig'))
    if 'Map' not in d or 'MapTiles' not in d['Map']:
        continue
    tiles = d['Map']['MapTiles']
    n = sum(1 for t in tiles if t and (t['Walkability'] & 2))
    res[mid] = (n, len(tiles))
for mid in CHAIN:
    print('chain map %3d: cuttable cells %d of %d' % (mid, *res.get(mid, (-1, -1))))
print('map 14:', res.get(14))
print('maps with cuttable cells:', sum(1 for v in res.values() if v[0] > 0), 'of', len(res))
