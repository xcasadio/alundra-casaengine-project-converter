"""c_rock_scan2.py X0 X1 OUT - like c_rock_scan.py but a departure whose 0x95 never fires is printed as such."""
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'bench'))
import r2_rock as RK
res = []
for x in range(int(sys.argv[1]), int(sys.argv[2]) + 1):
    lines = []
    ev = RK.run(x, out=lines.append)
    if ev['seen'] is None:
        res.append('x=%d K=t%s bomb_K=%s bomb_rest=%s 0x95 NEVER 1 (no program start) hero_hp_hist=%s' % (x, ev['K'], ev.get('bomb_at_K'), ev['bomb_rest'], ev['hp_hist']))
        continue
    RK.report(ev, x, out=lines.append)
    res.append([l for l in lines if l.startswith('ONELINE')][0])
open(sys.argv[3], 'w', encoding='utf-8', newline='\n').write('\n'.join(res) + '\n')
print('\n'.join(res))
