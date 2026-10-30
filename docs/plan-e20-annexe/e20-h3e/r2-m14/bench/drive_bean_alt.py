"""drive_bean_alt.py OUTDIR - the alternate FLAT pixel for the full symmetric edge table: Beannoid and bomb at (276, 536) (tile (11, 33), height byte 5 = 80 px; the window 100 x 64 px around it is one height, walkable), hero S at (276, 616) (tile (11, 38): |dy| = 5 from the Beannoid)."""
import sys, os
import r2_bean as B
OUT = sys.argv[1]; os.makedirs(OUT, exist_ok=True)
BEAN = (276, 536); HERO = (276, 616)
summary = []
def go(name, hero, bean, bomb, **kw):
    lines = []
    ev = B.run(hero, bean, bomb, quiet=True, out=lines.append, **kw)
    B.summarize(ev, out=lines.append)
    open(os.path.join(OUT, name + '.txt'), 'w', encoding='utf-8', newline='\n').write('\n'.join(lines) + '\n')
    one = [l for l in lines if l.startswith('ONELINE')][0]
    summary.append('%-26s hero %-12s bean %-12s bomb %-12s %s' % (name, hero, bean, bomb, one[8:]))
go('alt_main', HERO, BEAN, BEAN)
for dx, dy in [(33, 0), (34, 0), (-33, 0), (-34, 0), (0, 22), (0, 23), (0, -22), (0, -23), (33, 22), (34, 22), (33, 23), (-33, 22), (-34, 22), (-33, 23), (33, -22), (34, -22), (33, -23), (-33, -22), (-34, -22), (-33, -23), (20, 10)]:
    go('alt_edge_dx%+d_dy%+d' % (dx, dy), HERO, BEAN, (BEAN[0] + dx, BEAN[1] + dy))
open(os.path.join(OUT, 'SUMMARY.txt'), 'w', encoding='utf-8', newline='\n').write('\n'.join(summary) + '\n')
print('done', OUT, len(summary))
