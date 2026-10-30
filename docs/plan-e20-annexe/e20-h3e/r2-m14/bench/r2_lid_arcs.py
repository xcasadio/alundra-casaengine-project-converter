"""r2_lid_arcs.py - point (5): the lid 243 of the map 14 PRESENT (activated, at (476, 180, z 80), the position after C[2]) in each arc geometry; its touch pointer (+0x224, what the opcode 0x87 [128, 3] of D[1] reads) and its status are watched every tick.
The lid is born by the real SpawnWarpEntity (global sprite 243) after the world is built; the arcs are the unchanged scripts of this folder (r2_bean, r2_grass, r2_rock) with their hooks.
usage: python -B r2_lid_arcs.py OUT"""
import sys
import r2lib as L
from r2lib import *
import r2_bean as B
import r2_grass as GR
import r2_rock as RK

LID = (476, 180, 80)
res = []


class Watch:
    def __init__(self):
        self.lid = None
        self.touch = []
        self.status = set()
        self.dist = None

    def post_world(self, m):
        self.lid = spawn_page(m, 0, 243, LID[0], LID[1], LID[2])
        assert self.lid

    def after_tick(self, m, t):
        if m.peek(self.lid + 0x224) != 0:
            self.touch.append(t)
        self.status.add(m.peeks(self.lid + 0x10))


def arc(name, fn):
    w = Watch()
    fn(w)
    res.append('%-34s lid touched at ticks %s ; lid statuses seen %s' % (name, w.touch[:5] if w.touch else 'NEVER', sorted(w.status)))


BEAN = (540, 552)
arc('bean main (hero N, bomb on it)', lambda w: B.run((540, 472), BEAN, BEAN, quiet=True, out=lambda l: None, extra_indices=(243,), post_world=w.post_world, after_tick=w.after_tick))
arc('bean hero W', lambda w: B.run((420, 552), BEAN, BEAN, quiet=True, out=lambda l: None, extra_indices=(243,), post_world=w.post_world, after_tick=w.after_tick))
arc('grass seed 12345679 hero 780', lambda w: GR.run((780, 696), (684, 696), seed=0x12345679, out=lambda l: None, extra=(243,), post_world=w.post_world, after_tick=w.after_tick))
arc('grass seed 12345678 hero 756', lambda w: GR.run((756, 696), (684, 696), seed=0x12345678, out=lambda l: None, extra=(243,), post_world=w.post_world, after_tick=w.after_tick))
for x in (300, 308, 312, 316, 324):
    arc('rock x=%d' % x, lambda w, x=x: RK.run(x, out=lambda l: None, extra_indices=(243,), post_world=w.post_world, after_tick=w.after_tick))
# a control: the bomb ON the lid is touched (so the watch works)
def control(w):
    m, cells = make_world(14, (100, 100), 'down', indices=(1, 2, 243) + LOOT)
    w.post_world(m)
    b = spawn_page(m, 0, 2, LID[0], LID[1] + 10, LID[2])        # 10 px south of the lid: on the row y = 180 itself the bomb's footprint touches the wall of the row 10 (height byte 18) and the bomb is lifted onto it
    m.poke(b + 0x274, 2)
    pad = W.Pad()
    for k in range(1, 41):
        m.tick_no = k
        W.tick(m, pad, 0, check_pad=False)
        w.after_tick(m, k)
arc('control: bomb 10 px south of the lid', control)
# distances from each arc bomb to the lid
for name, bx, by in (('bean arc bomb (540, 552)', 540, 552), ('grass bomb (684, 696)', 684, 696), ('rock bombs at K (274, 408)', 274, 408), ('rock bomb at K, x=324 (282.66, 408)', 282.66, 408)):
    res.append('distance from %s to the lid (476, 180): dx %+.2f, dy %+.2f' % (name, bx - LID[0], by - LID[1]))
open(sys.argv[1], 'w', encoding='utf-8', newline='\n').write('\n'.join(res) + '\n')
print('\n'.join(res))
