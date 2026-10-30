"""c_bean_frac.py OUT - critic: the edges of the Beannoid zone with FRACTIONAL bomb positions (the report's edges are integer pixels).  Hero N (540, 472), Beannoid (540, 552), bomb at Beannoid + (dx, dy) with a fractional part; first contact tick relative to K."""
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'bench'))
import r2_bean as B
out = []
def go(dx, dy):
    ev = B.run((540, 472), (540, 552), (540 + dx, 552 + dy), quiet=True, out=lambda l: None, nticks=60)
    K = ev['K']
    return ('K%+d' % (ev['contact'] - K)) if ev['contact'] else '-'
for dx in (33.0, 33.25, 33.5, 33.75, 33.9375, 34.0, -33.0, -33.5, -33.9375, -34.0, -34.0625):
    out.append('bomb dx %+8.4f dy 0 : %s' % (dx, go(dx, 0)))
for dy in (22.0, 22.5, 22.9375, 23.0, 23.0625):
    out.append('bomb dx 0 dy %+8.4f : %s' % (dy, go(0, dy)))
open(sys.argv[1], 'w', encoding='utf-8', newline='\n').write('\n'.join(out) + '\n')
print('\n'.join(out))
