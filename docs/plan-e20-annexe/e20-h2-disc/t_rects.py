"""Largest axis-aligned rectangle of sand cells (slope 3, walkability 0x18) of a single height byte, per sand map.  Recipes need a spot whose four hero corners are sand at one height.  Read-only."""
import sys, os, json
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import corpus
names = corpus.names()
census = json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'gp_census.json')))

def largest_rect(grid, W, H, h):
    # classic histogram method on cells equal to h
    best = (0, None)
    heights = [0] * W
    for r in range(H):
        for c in range(W):
            heights[c] = heights[c] + 1 if grid[r * W + c] == h else 0
        stack = []
        for c in range(W + 1):
            cur = heights[c] if c < W else 0
            start = c
            while stack and stack[-1][1] >= cur:
                s, hh = stack.pop()
                area = hh * (c - s)
                if area > best[0]:
                    best = (area, (s, r - hh + 1, c - s, hh))
                start = s
            stack.append((start, cur))
    return best

for mid in sorted(int(k) for k in census):
    d = corpus.load_map(mid)
    W = d['Map']['Width']; H = d['Map']['Height']
    tiles = d['Map']['MapTiles']
    hs = sorted({t['Height'] for t in tiles if (((t['GroundProperty'] << 8) & 0xE00) >> 9) == 3})
    out = []
    for h in hs:
        grid = [h if ((((t['GroundProperty'] << 8) & 0xE00) >> 9) == 3 and t['Walkability'] == 0x18 and t['Height'] == h) else -1 for t in tiles]
        area, rect = largest_rect(grid, W, H, h)
        if area >= 6:
            out.append((area, h, rect))
    out.sort(reverse=True)
    print(mid, names.get(mid), "best sand rectangles (area, height byte, (col,row,w,h)):", out[:3])
