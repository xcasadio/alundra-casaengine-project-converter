"""ASCII view of a map: S = sand (slope 3) with its height byte as hex digit, '#' = wall (walkability & 0x40), '~' = deep water (gp slope 4), '.' = other walkable cell with its height 0..9 shown as a digit when sand-adjacent only."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import corpus
mid = int(sys.argv[1])
d = corpus.load_map(mid)
W = d['Map']['Width']; H = d['Map']['Height']
tiles = d['Map']['MapTiles']
def ch(t):
    sl = ((t['GroundProperty'] << 8) & 0xE00) >> 9
    if sl == 3:
        return '%X' % (t['Height'] & 15) if t['Walkability'] == 0x18 else '?'
    if t['Walkability'] & 0x40 or t['Walkability'] & 1 and False:
        return '#'
    if sl == 4: return '~'
    if t['GroundProperty'] & 0x80: return 'P'   # portal / special
    return '.'
rows = []
for r in range(H):
    rows.append(''.join(ch(tiles[r * W + c]) for c in range(W)))
# crop
used = [i for i, row in enumerate(rows) if any(x not in '.' for x in row)]
lo, hi = min(used), max(used)
print("map", mid, corpus.names().get(mid), "rows", lo, "-", hi)
for i in range(lo, hi + 1):
    print("%2d %s" % (i, rows[i]))
