"""drive_bean.py OUTDIR - every run of the arc (1) (the Beannoid under the bomb on the real cells of the map 14), each in its own file, plus SUMMARY.txt (one line per run).
Beannoid = record 1 of the placements: pixel (540, 552), z 48 px (cell (22, 34), height byte 3).  Bomb posed at the same pixel unless the run says otherwise.
Hero sides: all more than 4 tiles away in x or y (rel >= 4 in one axis: BeannoideAi.cs:52 'near4 = rel[0] < 4 && rel[1] < 4')."""
import sys
import os
import r2_bean as B

OUT = sys.argv[1]
os.makedirs(OUT, exist_ok=True)
BEAN = (540, 552)
SIDES = {
    'N':  (540, 472),     # tile (22, 29): |dy| = 5
    'S':  (540, 632),     # tile (22, 39): |dy| = 5
    'E':  (660, 552),     # tile (27, 34): |dx| = 5
    'W':  (420, 552),     # tile (17, 34): |dx| = 5
    'NW': (420, 472),     # tile (17, 29): |dx| = 5, |dy| = 5
    'NE': (660, 472),     # tile (27, 29): |dx| = 5, |dy| = 5
}
summary = []


def go(name, hero, bean, bomb, **kw):
    lines = []
    quiet = kw.pop('quiet', True)
    ev = B.run(hero, bean, bomb, quiet=quiet, out=lines.append, **kw)
    B.summarize(ev, out=lines.append)
    open(os.path.join(OUT, name + '.txt'), 'w', encoding='utf-8', newline='\n').write('\n'.join(lines) + '\n')
    one = [l for l in lines if l.startswith('ONELINE')][0]
    summary.append('%-28s hero %-12s bean %-12s bomb %-12s %s' % (name, hero, bean, bomb, one[8:]))
    return ev


# 1. the main geometry, the full per-tick log (quiet off)
go('b1_main_heroN', SIDES['N'], BEAN, BEAN, quiet=False)
# 2. the six sides, bomb on the Beannoid
for s, h in SIDES.items():
    go('b1_side_%s' % s, h, BEAN, BEAN)
# 3. the zone edges (hero N), bomb at Beannoid + (dx, dy)
for dx, dy in [(0, 0), (33, 0), (34, 0), (-33, 0), (-34, 0), (0, 22), (0, 23), (0, -22), (0, -23),
               (33, 22), (34, 22), (33, 23), (-33, 22), (-34, 22), (-33, 23), (33, -22), (34, -22), (33, -23), (-33, -22), (-34, -22), (-33, -23), (20, 10)]:
    go('b2_edge_dx%+d_dy%+d' % (dx, dy), SIDES['N'], BEAN, (BEAN[0] + dx, BEAN[1] + dy))
# 3b. the north side scan (the bomb north of the Beannoid by n; the cell (22, 32) is one step higher: height byte 4, 64 px)
for n in range(15, 25):
    go('b2_northscan_n%d' % n, SIDES['N'], BEAN, (BEAN[0], BEAN[1] - n))
# 4. the animation of the Beannoid at the explosion (0 rest, 1 walk, 3 lunge, 4 wake, 7 hurt)
for an in (0, 1, 3, 4, 7):
    go('b1_anim%d' % an, SIDES['N'], BEAN, BEAN, anim=an)
# 5. K4 parity: no per-frame step
go('b1_nopf', SIDES['N'], BEAN, BEAN, pf=False)
# 6. z = 0 given to the interface (the cell is 48 px high)
go('b1_z0', SIDES['N'], BEAN, BEAN, bean_z=0, bomb_z=0)
# 7. the wake boundary: the hero within 3 tiles (wakes) / exactly 4 (dormant), north and west, bomb away from everything (bomb on the Beannoid)
for nm, h in [('wake_dy3', (540, 504)), ('wake_dy4', (540, 488)), ('wake_dx3', (468, 552)), ('wake_dx4', (444, 552)), ('wake_dx3dy3', (468, 504)), ('wake_dx4dy4', (444, 488))]:
    go('b1_%s' % nm, h, BEAN, BEAN)
open(os.path.join(OUT, 'SUMMARY.txt'), 'w', encoding='utf-8', newline='\n').write('\n'.join(summary) + '\n')
print('done', OUT, len(summary))
