"""Critic: for every native magic pot, record Height (z in 8 px units?) against the cell height under the pot (16 px units): does the pot's origin sit on the terrain? Read-only."""
import sys
sys.stdout.reconfigure(encoding='utf-8')
sys.path.insert(0, 'C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-feedback/h3c-beans/tools/corpus')
import m
POT = [12, 14, 15, 17, 60, 77, 139, 144, 145, 342, 356, 380, 407, 431, 439, 447]
bad = 0
tot = 0
for mid in POT:
    mp = m.Map(mid)
    for r in mp.records:
        if 'Pot magique' not in r.get('EntityName', ''):
            continue
        x, y, h = int(r['XPos']), int(r['YPos']), int(r['Height'])
        tx, ty = x // 2, y // 2
        ch = mp.cell('height', tx, ty)
        # footprint corners: the pot box is 24 x 16 px; XPos/YPos are in half-cell units, odd = straddles
        odd = (x % 2, y % 2)
        cells = set()
        for dx in (0, 1 if x % 2 else 0):
            for dy in (0, 1 if y % 2 else 0):
                cx, cy = tx + dx, ty + dy
                cells.add((cx, cy, mp.cell('height', cx, cy)))
        maxh = max(c[2] for c in cells)
        tot += 1
        flag = '' if h == 2 * maxh else '  <-- Height != 2*maxcell'
        if flag:
            bad += 1
        print('map %3d rec %2d pos (%2d,%2d) odd=%s recH %2d cellH %2d footprint cells %s%s' % (mid, int(r['Index']), x, y, odd, h, ch, sorted(cells), flag))
print('pots', tot, 'mismatch', bad)
