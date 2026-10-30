"""rock_child_path.py - the child of the rock (sprite 115) tick by tick from its birth (P+25) to its landing, departure 300 (the path is the same for 304..312 : the direction 24 = east, the block is the same) : x, y, z (px), status, ground flag, target animation."""
import sys
import r2lib as L
from r2lib import *
import r2_rock as RK
ev = RK.run(300, out=lambda l: None, walk=[(320, 326, 'left')])
P = ev['seen']
print('departure 300, P = t%d (K+%d), K = t%d' % (P, P - ev['K'], ev['K']))
for row in ev['child_path']:
    t = row[0]
    if t > ev['landed'] + 4:
        break
    print('t%d  P+%-3d K+%-3d  x %.3f y %.3f z %.3f  status %d ground %d anim %d' % (t, t - P, t - ev['K'], row[1], row[2], row[3], row[4], row[5], row[6]))
