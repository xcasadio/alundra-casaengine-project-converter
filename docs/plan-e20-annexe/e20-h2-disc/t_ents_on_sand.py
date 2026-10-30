"""Entities (map placements) whose cell (XPos//2, YPos//2) is a sand cell (slope 3).  Names: the global bank name (EntityNames.csv, index < 256 and no local override) or 'local#<n>' with the sprite-record sizes.  Read-only."""
import sys, os, json, csv, collections
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import corpus
sys.stdout.reconfigure(encoding='utf-8')
P = corpus.P
rows = list(csv.reader(open(P + 'alundra-datas-analyser/AlundraTools/AlundraTools/EntityNames.csv', encoding='utf-8-sig'), delimiter=';'))[1:]
names = corpus.names()
census = json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'gp_census.json')))
spr = json.load(open(P + 'alundra-project/Data/sprite-records.json', encoding='utf-8'))
# alundra-project Maps carry per-map entity names? use the global names only
for mid in sorted(int(k) for k in census):
    d = corpus.load_map(mid)
    W = d['Map']['Width']
    tiles = d['Map']['MapTiles']
    si = d['SpriteInfo']
    st = si.get('SpriteTable') or []
    ents = (si.get('Entities') or {}).get('Entities') or []
    cnt = collections.Counter()
    for e in ents:
        if not e:
            continue
        cx, cy = e['XPos'] // 2, e['YPos'] // 2
        if not (0 <= cx < W and 0 <= cy < d['Map']['Height']):
            continue
        t = tiles[cy * W + cx]
        if (((t['GroundProperty'] << 8) & 0xE00) >> 9) != 3:
            continue
        idx = e['SpriteTableIndex']
        local = idx < len(st) and st[idx] != -1
        nm = ('local#%d' % idx) if local else (rows[idx][1] if idx < len(rows) else str(idx))
        cnt[nm] += 1
    if cnt:
        print("map %d (%s): entities on sand cells: %s" % (mid, names.get(mid), dict(cnt.most_common(12))))
