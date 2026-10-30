"""c_rock_scan.py X0 X1 OUT - critic: the integrated rock key (r2_rock.run, unchanged) for every departure X0..X1: bomb at rest, P, hurt tick, landing, pickup tick, final hp."""
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'bench'))
import r2_rock as RK
res = []
for x in range(int(sys.argv[1]), int(sys.argv[2]) + 1):
    lines = []
    ev = RK.run(x, out=lines.append)
    RK.report(ev, x, out=lines.append)
    res.append([l for l in lines if l.startswith('ONELINE')][0])
open(sys.argv[3], 'w', encoding='utf-8', newline='\n').write('\n'.join(res) + '\n')
