"""Connected components (4-neighbourhood) of sand cells of ONE height byte: the region a hero under the cape cannot leave (cell rule of 0x80037488, approximated at cell level; the hero box spans up to 2x2 cells so a region must be at least that thick).  Read-only."""
import sys, os, json, collections
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import corpus
names = corpus.names()
census = json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'gp_census.json')))
for mid in sorted(int(k) for k in census):
    d = corpus.load_map(mid)
    W = d['Map']['Width']; H = d['Map']['Height']
    tiles = d['Map']['MapTiles']
    def key(c, r):
        t = tiles[r * W + c]
        if ((((t['GroundProperty'] << 8) & 0xE00) >> 9) == 3) and t['Walkability'] == 0x18:
            return t['Height']
        return None
    seen = set(); comps = []
    for r in range(H):
        for c in range(W):
            h = key(c, r)
            if h is None or (c, r) in seen:
                continue
            q = [(c, r)]; seen.add((c, r)); cells = []
            while q:
                x, y = q.pop()
                cells.append((x, y))
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    nx, ny = x + dx, y + dy
                    if 0 <= nx < W and 0 <= ny < H and (nx, ny) not in seen and key(nx, ny) == h:
                        seen.add((nx, ny)); q.append((nx, ny))
            comps.append((len(cells), h))
    comps.sort(reverse=True)
    print(mid, names.get(mid), "components (size, height):", comps[:6], "n=", len(comps))
