"""c_walkmargin.py X OUT - critic: the walk of T4.4 (Left held from the tick 320 = K+74) shortened: the number of walking ticks L (320 .. 320+L-1) needed to take the heart, per departure.  Unchanged r2_rock.run, hp0 = 10 (the pickup tick is read from the child's status)."""
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'bench'))
import r2_rock as RK
x = int(sys.argv[1])
out = []
for L in range(1, 10):
    ev = RK.run(x, out=lambda l: None, walk=[(320, 320 + L - 1, 'left')])
    K = ev['K']
    out.append('departure %d, walk %d tick(s) (K+74 .. K+%d) : child taken %s ; hero end %s' % (x, L, 73 + L, ('K%+d' % (ev['picked'][0] - K)) if ev['picked'] else 'NEVER', ev['hero_path'][-1][1:3] if ev['hero_path'] else None))
open(sys.argv[2], 'w', encoding='utf-8', newline='\n').write('\n'.join(out) + '\n')
print('\n'.join(out))
