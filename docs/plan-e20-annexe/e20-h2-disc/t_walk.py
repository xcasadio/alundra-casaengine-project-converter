import sys, os, json, collections
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import corpus
wk_all = collections.Counter(); wk_by_gp = collections.defaultdict(collections.Counter)
for mid in corpus.map_ids():
    d = corpus.load_map(mid)
    for t in d['Map']['MapTiles']:
        wk_all[t['Walkability']] += 1
        wk_by_gp[t['GroundProperty'] & 0xE][t['Walkability']] += 1
print("walkability overall:", dict(sorted(wk_all.items())))
for g in sorted(wk_by_gp):
    print("gp&0xE=%d (slope %d): %s" % (g, g >> 1, dict(sorted(wk_by_gp[g].items()))))
