"""drive_rock.py OUTDIR - arc (4): the integrated key of the rock of the map 14 from the east, departures 300, 304, 308, 312, 316, 324 (y = 408, facing west).  Each report in its own file + SUMMARY.txt."""
import sys, os, io
import r2_rock as RK
OUT = sys.argv[1]; os.makedirs(OUT, exist_ok=True)
summary = []
def go(name, x, **kw):
    lines = []
    ev = RK.run(x, out=lines.append, **kw)
    RK.report(ev, x, out=lines.append)
    open(os.path.join(OUT, name + '.txt'), 'w', encoding='utf-8', newline='\n').write('\n'.join(lines) + '\n')
    one = [l for l in lines if l.startswith('ONELINE')][0]
    summary.append('%-26s %s' % (name, one[8:]))
for x in (300, 304, 308, 312, 316, 324):
    go('rock_x%d_nowalk' % x, x)
for x in (300, 304, 308, 312):
    go('rock_x%d_walk_K74_K80' % x, x, walk=[(320, 326, 'left')])
for x in (316, 324):
    go('rock_x%d_hp5_nowalk' % x, x, hp0=5)
go('rock_x300_pf', 300, pf=True)
go('rock_x316_pf', 316, pf=True)
open(os.path.join(OUT, 'SUMMARY.txt'), 'w', encoding='utf-8', newline='\n').write('\n'.join(summary) + '\n')
print('done', OUT, len(summary))
