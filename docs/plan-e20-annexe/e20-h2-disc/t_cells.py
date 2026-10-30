import sys, os, json, collections
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import corpus
names = corpus.names()
census = json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'gp_census.json')))
# For every map with slope-3 cells: walkability values and heights on those cells
print("map | name | n_slope3 | walkability(top) | heights(top) | tile 'Slope' field (top)")
for mid in sorted(int(k) for k in census):
    d = corpus.load_map(mid)
    tiles = d['Map']['MapTiles']
    W = d['Map']['Width']
    wk = collections.Counter(); hh = collections.Counter(); sl = collections.Counter()
    n = 0
    for t in tiles:
        if (((t['GroundProperty'] << 8) & 0xE00) >> 9) == 3:
            n += 1; wk[t['Walkability']] += 1; hh[t['Height']] += 1; sl[t['Slope']] += 1
    print(mid, '|', names.get(mid), '|', n, '|', wk.most_common(4), '|', hh.most_common(5), '|', sl.most_common(4))
