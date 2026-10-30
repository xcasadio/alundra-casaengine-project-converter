"""e2_support.py - E20.e2 T0 (d), P2 on an entity: the floor (+0x134) of the binary under a hero that rests on a solid entity.  A Beannoid of map 14 (the target of the harness) is made collidable (flags |= 0x80),
the hero is posed 80 px above it and falls on it; the script prints, tick by tick, the hero's z, its floor and the target's modded z and size.  Nothing is written but the stdout.
usage:  python -B -I e2_support.py
"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, 'base', 'tools'))
sys.path.insert(0, os.path.join(HERE, 'base'))
sys.path.insert(0, r'C:\Users\casad\AppData\Roaming\Python\Python314\site-packages')
import rworld as R
import c1world as C

HERO = R.HERO


def ev(m, slots):
    m.poke(HERO + 0x11C, (m.peeks(C.ent(slots[0]) + 0x11C) + 80 * 65536) & 0xFFFFFFFF)


def solid(m, slot):
    m.poke(C.ent(slot) + 0x6C, m.peek(C.ent(slot) + 0x6C) | 0x80)


res = R.run_r(dict(name='S', desc='', hero_px=(252, 96), targets=((20, 11, 0),), n=26, pad=[(1, 0)], events={1: ev}, target_init={0: solid}))
m = res['machine']
e = C.ent(res['meta']['target_slots'][0])
print('# the hero (252,96) above a solid Beannoid at the ground; raw 16.16 values')
for r in [res['pre']] + res['rows']:
    h = r['hero']
    print('t%2d hero_z=0x%X floor=0x%X terrain=0x%X on_ground=%d target_z=0x%X' % (r['tick'], h['pos_z'] & 0xFFFFFFFF, h['floor'] & 0xFFFFFFFF, h['terrain'] & 0xFFFFFFFF, h['on_ground'], r['targets'][0]['pos_z'] & 0xFFFFFFFF))
tz = m.peeks(e + 0x11C)
mz = m.peeks(e + 0x1E0)
dz = m.peeks(e + 0x1F8)
print('target: pos_z(+0x11C)=0x%X modded_z(+0x1E0)=0x%X tsize_z(+0x1F8)=0x%X flags=0x%X' % (tz & 0xFFFFFFFF, mz & 0xFFFFFFFF, dz & 0xFFFFFFFF, m.peek(e + 0x6C)))
rest = res['rows'][21]            # tick 22: the hero rests on the target (the target walks away from tick 24)
print('tick 22: floor - (target z + tsize_z) = %d raw unit(s)' % (rest['hero']['floor'] - (rest['targets'][0]['pos_z'] + dz)))
