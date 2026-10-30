"""Chests (global sprite 30, no local override) standing on a sand cell (slope 3) or next to one: map, cell, height byte of the cell, Contents (item id), name of the item.  Read-only."""
import sys, os, json, csv
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import corpus
sys.stdout.reconfigure(encoding='utf-8')
rows = list(csv.reader(open(corpus.P + 'alundra-datas-analyser/AlundraTools/AlundraTools/EntityNames.csv', encoding='utf-8-sig'), delimiter=';'))[1:]
def iname(i): return rows[30 + i][1] if 0 < i < 98 else str(i)
names = corpus.names()
census = json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'gp_census.json')))
for mid in sorted(int(k) for k in census):
    d = corpus.load_map(mid)
    W = d['Map']['Width']; H = d['Map']['Height']
    tiles = d['Map']['MapTiles']
    si = d['SpriteInfo']; st = si.get('SpriteTable') or []
    for k, e in enumerate((si.get('Entities') or {}).get('Entities') or []):
        if not e or e['SpriteTableIndex'] != 30 or st[30] != -1:
            continue
        cx, cy = e['XPos'] // 2, e['YPos'] // 2
        def sl(c, r):
            if not (0 <= c < W and 0 <= r < H): return None
            t = tiles[r * W + c]; return ((t['GroundProperty'] << 8) & 0xE00) >> 9
        here = sl(cx, cy)
        near = [(dc, dr) for dc in (-1, 0, 1) for dr in (-1, 0, 1) if sl(cx + dc, cy + dr) == 3]
        if here == 3 or near:
            t = tiles[cy * W + cx]
            print("map %d (%s) chest#%d cell=(%d,%d) h=%d on_sand=%s sand_neighbours=%d contents=%s (%s)" % (mid, names.get(mid), k, cx, cy, t['Height'], here == 3, len(near), e['Contents'], iname(e['Contents'])))
